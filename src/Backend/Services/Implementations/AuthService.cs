using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Entities.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Repositories.UnitOfWork;
using Entities.DTOs;
using Entities.Exceptions;
using Services.Interfaces;
using Services.Security;
using Services.Configuration;

namespace Services.Implementations;

/// <summary>Điều phối đăng ký, xác thực email, đăng nhập và vòng đời các token phiên.</summary>
public sealed partial class AuthService(IUnitOfWork unitOfWork, IProfileService profiles,
    IConfiguration configuration, IEmailSender emailSender, TimeProvider clock, ServerSettings settings,
    Services.Workers.PasswordRecoveryMailQueue? recoveryMail = null) : IAuthService
{
    const string GameRefreshTokenPrefix = "game.";

    string SigningKey => configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is required.");
    DateTime UtcNow => clock.GetUtcNow().UtcDateTime;
    /// <summary>Trim and lowercase the email before account lookup.</summary>
    static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    /// <summary>Check active status for accounts outside the ranked bot roster.</summary>
    static bool Active(User user) => !PickleVerse.Multiplayer.RankedBotAccounts.Contains(user.Userid.ToString("N")) && user.Status == UserStatus.Active;
    /// <summary>Convert a refresh token into its stored hash for lookup and comparison.</summary>
    static string HashRefreshToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    /// <summary>Create an unsuccessful authentication response with a client-facing code and message.</summary>
    static AuthResponse Failure(string message, string code) => new() { Message = message, Code = code };
    /// <summary>Generate the fallback display name for a newly registered player.</summary>
    static string DefaultPlayerName() => "player" + RandomNumberGenerator.GetHexString(12, lowercase: true);

    static Playerprofile NewPlayerProfile(Guid userId, bool isMale = true) => new()
    {
        Userid = userId,
        Playername = DefaultPlayerName(),
        Avatar = "initial",
        Elo = 100,
        Ismale = isMale,
        Level = 1,
        Daystreak = 1
    };

    /// <summary>Luồng đăng ký: kiểm tra email/mật khẩu, tạo user và profile, lưu OTP rồi gửi email; chưa cấp token ở bước này.</summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (!PasswordPolicy.IsValid(request.Password))
            return Failure(PasswordPolicy.Message, "invalid_password_format");
        if (string.IsNullOrWhiteSpace(request.ConfirmPassword) ||
            !string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            return Failure("Mật khẩu xác nhận chưa khớp.", "password_confirmation_mismatch");
        var email = NormalizeEmail(request.Email);
        if (await unitOfWork.Users.GetByEmailAsync(email) != null)
            return Failure("Email đã được đăng ký. Nếu chưa xác thực, hãy dùng chức năng gửi lại mã.", "email_exists");
        emailSender.EnsureConfigured();
        var role = await unitOfWork.Users.GetRoleByNameAsync("Player")
            ?? throw new AppException("Máy chủ chưa khởi tạo vai trò Player.", HttpStatusCode.ServiceUnavailable);
        var user = new User
        {
            Userid = Guid.NewGuid(),
            Email = email,
            Passwordhash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Roleid = role.Roleid,
            Status = UserStatus.Active,
            Createdat = UtcNow
        };
        var profile = NewPlayerProfile(user.Userid, request.IsMale);
        var code = EmailOtpPolicy.Generate();
        unitOfWork.Users.PrepareCreate(user);
        await unitOfWork.Profiles.AddProfileAsync(profile);
        await unitOfWork.Users.SaveEmailChallengeAsync(NewEmailChallenge(user.Userid, EmailChallengePurpose.VerifyEmail, code));
        for (int attempt = 0; ; attempt++)
        {
            await unitOfWork.BeginTransactionAsync();
            try
            {
                await unitOfWork.CommitTransactionAsync();
                break;
            }
            catch (Exception ex) when (attempt < 2 && PersistenceErrors.IsUniqueViolation(ex, "playerprofiles_playername_key"))
            {
                await unitOfWork.RollbackTransactionAsync();
                profile.Playername = DefaultPlayerName();
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }
        // Nếu gửi email lỗi, user vẫn ở trạng thái chưa xác thực và có thể gọi resend-otp để nhận mã khác.
        await emailSender.SendVerificationCodeAsync(email, code);
        return new AuthResponse
        {
            Success = true,
            Code = "verification_required",
            Message = "Đã đăng ký. Hãy nhập mã được gửi tới email để kích hoạt tài khoản.",
            OtpLifetimeMinutes = settings.Otp.LifetimeMinutes,
            OtpResendCooldownSeconds = settings.Otp.ResendCooldownSeconds
        };
    }

    /// <summary>Tạo OTP theo mục đích và lưu giá trị băm cùng thời hạn sử dụng.</summary>
    EmailChallenge NewEmailChallenge(Guid userId, EmailChallengePurpose purpose, string code)
    {
        var createdAt = UtcNow;
        var challenge = new EmailChallenge
        {
            UserId = userId,
            Purpose = purpose,
            ChallengeId = Guid.NewGuid(),
            CreatedAt = createdAt,
            ExpiresAt = createdAt.AddMinutes(settings.Otp.LifetimeMinutes)
        };
        challenge.TokenHash = EmailOtpPolicy.Hash(challenge, code, SigningKey);
        return challenge;
    }

    /// <summary>Luồng verify: tìm user, khóa bản ghi, kiểm tra OTP/hạn/số lần thử rồi đánh dấu email đã xác thực.</summary>
    public async Task<bool> VerifyEmailAsync(VerifyEmailRequest request)
    {
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user == null || !Active(user))
            return false;
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            if (!Active(user) || user.IsVerified)
            {
                await unitOfWork.RollbackTransactionAsync();
                return false;
            }
            var challenge = await unitOfWork.Users.GetEmailChallengeAsync(user.Userid, EmailChallengePurpose.VerifyEmail);
            if (challenge == null || !EmailOtpPolicy.CanVerify(challenge, UtcNow, settings.Otp.MaxAttempts))
            {
                await unitOfWork.RollbackTransactionAsync();
                return false;
            }
            bool matches = EmailOtpPolicy.Matches(challenge, request.Token, SigningKey);
            if (matches)
            {
                user.IsVerified = true;
                challenge.Consumed = true;
            }
            else challenge.FailedAttempts++;
            await unitOfWork.CommitTransactionAsync();
            return matches;
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    /// <summary>Luồng gửi lại OTP: khóa user, kiểm tra đã xác thực/cooldown, lưu mã mới rồi gửi email.</summary>
    public async Task<ResendOtpResponse> ResendOtpAsync(ResendOtpRequest request)
    {
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user == null || !Active(user))
            return OtpReceipt();
        await unitOfWork.BeginTransactionAsync();
        string code;
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            if (user.IsVerified)
            {
                await unitOfWork.RollbackTransactionAsync();
                return new ResendOtpResponse
                {
                    Code = "email_already_verified",
                    Message = "Email đã được xác thực. Hãy đăng nhập bằng email và mật khẩu đã đăng ký."
                };
            }
            var prior = await unitOfWork.Users.GetEmailChallengeAsync(user.Userid, EmailChallengePurpose.VerifyEmail);
            if (prior != null && prior.CreatedAt.AddSeconds(settings.Otp.ResendCooldownSeconds) > UtcNow)
                throw new AppException($"Vui lòng chờ ít nhất {settings.Otp.ResendCooldownSeconds} giây trước khi gửi lại mã.", HttpStatusCode.TooManyRequests);
            emailSender.EnsureConfigured();
            code = EmailOtpPolicy.Generate();
            await unitOfWork.Users.SaveEmailChallengeAsync(NewEmailChallenge(user.Userid, EmailChallengePurpose.VerifyEmail, code));
            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
        await emailSender.SendVerificationCodeAsync(user.Email, code);
        return OtpReceipt();
    }

    /// <summary>Đóng gói thời hạn OTP và thời gian chờ để API trả cho client.</summary>
    ResendOtpResponse OtpReceipt() => new()
    {
        OtpLifetimeMinutes = settings.Otp.LifetimeMinutes,
        OtpResendCooldownSeconds = settings.Otp.ResendCooldownSeconds
    };

    /// <summary>Luồng login: xác minh mật khẩu và điều kiện tài khoản, thu hồi token cũ, lưu refresh token mới rồi tạo phản hồi phiên.</summary>
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (!PasswordPolicy.IsValid(request.Password))
            return Failure(PasswordPolicy.Message, "invalid_password_format");
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user == null)
            return Failure("Email hoặc mật khẩu không chính xác.", "invalid_credentials");
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            if (PickleVerse.Multiplayer.RankedBotAccounts.Contains(user.Userid.ToString("N")) || !BCrypt.Net.BCrypt.Verify(request.Password, user.Passwordhash))
            { await unitOfWork.RollbackTransactionAsync(); return Failure("Email hoặc mật khẩu không chính xác.", "invalid_credentials"); }
            if (user.Role?.Roleid != user.Roleid)
                user.Role = await unitOfWork.Users.GetRoleByIdAsync(user.Roleid) ?? throw new InvalidOperationException("Account role is missing.");
            bool gameClient = request.Client == LoginRequest.GameClient;
            if (gameClient && user.Role.Rolename is not ("Player" or "Admin"))
                throw new ForbiddenException("Tài khoản này không được đăng nhập vào game.");
            bool adminWeb = request.Client == LoginRequest.AdminWebClient;
            if (adminWeb && user.Role.Rolename != "Admin")
                throw new ForbiddenException("Tài khoản của bạn không có vai trò Quản trị viên. Truy cập bị từ chối.");
            var rejected = await RejectIneligibleUserAsync(user);
            if (rejected != null) { await unitOfWork.RollbackTransactionAsync(); return rejected; }
            if (adminWeb && user.Status != UserStatus.Active)
                throw new ForbiddenException("Tài khoản quản trị đang bị hạn chế.");

            var adminProfile = adminWeb ? AdminProfileResponse.FromProfile(await unitOfWork.Users.GetAdminProfileAsync(user.Userid)) : null;
            if (gameClient && user.Role.Rolename == "Admin" && await unitOfWork.Profiles.GetByUserIdAsync(user.Userid) == null)
                await unitOfWork.Profiles.AddProfileAsync(NewPlayerProfile(user.Userid));

            user.Authversion = checked(user.Authversion + 1);
            await unitOfWork.Users.RevokeAllRefreshTokensAsync(user.Userid);
            if (gameClient || user.Role.Rolename == "Player") await unitOfWork.Game.RecordLogin(user.Userid, UtcNow);
            var refresh = NewRefreshToken(user.Userid, gameClient);
            await unitOfWork.Users.AddRefreshTokenAsync(refresh.Entity);
            await unitOfWork.CommitTransactionAsync();
            return await SignedInAsync(user, refresh.Raw, gameClient, adminProfile);
        }
        catch { await unitOfWork.RollbackTransactionAsync(); throw; }
    }

    /// <summary>Kiểm tra tài khoản có được đăng nhập không: đồng bộ hạn chế hiện hành và yêu cầu email đã xác thực.</summary>
    async Task<AuthResponse?> RejectIneligibleUserAsync(User user)
    {
        if (PickleVerse.Multiplayer.RankedBotAccounts.Contains(user.Userid.ToString("N")))
            return Failure("Tài khoản hệ thống không được đăng nhập.", "account_inactive");
        await ReconcileRestriction(user);
        return !user.IsVerified
            ? Failure("Email chưa được xác thực. Hãy nhập OTP hoặc yêu cầu gửi lại mã.", "email_not_verified") : null;
    }

    /// <summary>Luồng refresh: tìm token bằng hash, khóa user, kiểm tra hạn/thu hồi, xoay vòng token và trả JWT mới.</summary>
    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var hash = HashRefreshToken(request.RefreshToken);
        var snapshot = await unitOfWork.Users.GetRefreshTokenAsync(hash);
        if (snapshot == null)
            return Failure("Phiên đăng nhập không hợp lệ hoặc đã hết hạn.", "invalid_session");
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(snapshot.Userid);
            var token = await unitOfWork.Users.GetRefreshTokenAsync(hash);
            if (token == null || token.Isrevoked || token.Expiresat <= UtcNow)
            {
                await unitOfWork.RollbackTransactionAsync();
                return Failure("Phiên đăng nhập không hợp lệ hoặc đã hết hạn.", "invalid_session");
            }
            var user = await unitOfWork.Users.GetByIdWithRoleAsync(token.Userid);
            var rejected = user == null ? Failure("Không tìm thấy tài khoản.", "invalid_session") : await RejectIneligibleUserAsync(user);
            if (rejected != null)
            {
                await unitOfWork.RollbackTransactionAsync();
                return rejected;
            }
            // The prefix is part of the hashed credential, so a request cannot change the scope on refresh.
            bool gameClient = request.RefreshToken.StartsWith(GameRefreshTokenPrefix, StringComparison.Ordinal);
            var next = NewRefreshToken(token.Userid, gameClient);
            await unitOfWork.Users.RevokeRefreshTokenAsync(token);
            await unitOfWork.Users.AddRefreshTokenAsync(next.Entity);
            await unitOfWork.CommitTransactionAsync();
            return await SignedInAsync(user!, next.Raw, gameClient);
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    /// <summary>Luồng logout: xác nhận refresh token thuộc user, tăng phiên bản auth và thu hồi token để JWT cũ mất hiệu lực.</summary>
    public async Task<bool> LogoutAsync(Guid userId, string refreshToken)
    {
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(userId);
            var token = await unitOfWork.Users.GetRefreshTokenAsync(HashRefreshToken(refreshToken));
            // Lệnh logout đến trễ từ thiết bị cũ không được kết thúc phiên mới hơn.
            if (token != null && token.Userid == userId && !token.Isrevoked && token.Expiresat > UtcNow)
            {
                var user = await unitOfWork.Users.GetByIdAsync(userId);
                if (user != null)
                    user.Authversion = checked(user.Authversion + 1);
                await unitOfWork.Users.RevokeAllRefreshTokensAsync(userId);
            }
            await unitOfWork.CommitTransactionAsync();
            return true;
        }
        catch { await unitOfWork.RollbackTransactionAsync(); throw; }
    }

    /// <summary>Tạo refresh token ngẫu nhiên; chỉ hash được lưu trong database, token thô chỉ trả cho client.</summary>
    (string Raw, Refreshtoken Entity) NewRefreshToken(Guid userId, bool gameClient)
    {
        string raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        if (gameClient) raw = GameRefreshTokenPrefix + raw;
        return (raw, new Refreshtoken
        { Userid = userId, Tokenhash = HashRefreshToken(raw), Createdat = UtcNow, Expiresat = UtcNow.AddDays(settings.Authentication.RefreshTokenDays) });
    }

    /// <summary>Ghép phản hồi đăng nhập/gia hạn gồm access JWT, refresh token, profile và phạm vi truy cập.</summary>
    async Task<AuthResponse> SignedInAsync(User user, string refreshToken, bool gameClient, AdminProfileResponse? adminProfile = null) => new()
    {
        Success = true,
        Message = user.Status == UserStatus.Active ? "Đăng nhập thành công." : "Tài khoản đang bị hạn chế. Bạn có thể xem quyết định và gửi khiếu nại.",
        AccessScope = user.Status == UserStatus.Active ? SessionScope.Game : SessionScope.Appeals,
        AccessToken = GenerateJwtToken(user, gameClient),
        RefreshToken = refreshToken,
        Profile = gameClient || user.Role?.Rolename == "Player" ? await profiles.GetMyProfileAsync(user.Userid) : null,
        AdminProfile = adminProfile
    };

    /// <summary>Tạo JWT ngắn hạn chứa định danh, role, auth_version và scope; middleware dùng các claim này để kiểm tra request sau.</summary>
    string GenerateJwtToken(User user, bool gameClient)
    {
        string role = gameClient ? "Player" : user.Role?.Rolename ?? "Player";
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Userid.ToString()), new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Status == UserStatus.Active ? role : "Restricted"),
            new Claim("access_scope", StatusWire.Format(user.Status == UserStatus.Active ? SessionScope.Game : SessionScope.Appeals)),
            new Claim("auth_version", user.Authversion.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        var token = new JwtSecurityToken(configuration["Jwt:Issuer"] ?? "PickleVerseAPI",
            configuration["Jwt:Audience"] ?? "PickleVerseClient", claims,
            expires: UtcNow.AddHours(settings.Authentication.AccessTokenHours), signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
