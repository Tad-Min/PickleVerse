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

/// <summary>Coordinates credentials, profile creation, email verification, and versioned login sessions.</summary>
public sealed partial class AuthService(IUnitOfWork unitOfWork, IProfileService profiles,
    IConfiguration configuration, IEmailSender emailSender, TimeProvider clock, ServerSettings settings,
    Services.Workers.PasswordRecoveryMailQueue? recoveryMail = null) : IAuthService
{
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

    /// <summary>Create the account, initialize the player profile, and issue an email verification code.</summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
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
        var profile = new Playerprofile
        {
            Userid = user.Userid,
            Playername = DefaultPlayerName(),
            Avatar = "initial",
            Elo = 100,
            Ismale = request.IsMale,
            Level = 1,
            Daystreak = 1
        };
        var code = EmailOtpPolicy.Generate();
        unitOfWork.Users.PrepareCreate(user);
        await unitOfWork.Profiles.AddProfileAsync(profile);
        await unitOfWork.Users.AddVerificationEmailAsync(NewVerification(user, code));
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
        // Failed delivery leaves an unverified account that resend-otp can recover.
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

    /// <summary>Create a verification record with the OTP verifier and expiry.</summary>
    Verificationemail NewVerification(User user, string code) => new()
    {
        Userid = user.Userid,
        Email = user.Email,
        Token = EmailOtpPolicy.Hash(user.Userid, code, SigningKey),
        Createdat = UtcNow,
        Expiresat = UtcNow.AddMinutes(settings.Otp.LifetimeMinutes),
        Isverified = false
    };

    /// <summary>Verify an email address using the account's current one-time code.</summary>
    public async Task<bool> VerifyEmailAsync(VerifyEmailRequest request)
    {
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user == null || !Active(user))
            return false;
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            var record = await unitOfWork.Users.GetLatestVerificationEmailAsync(user.Userid);
            if (record == null || !EmailOtpPolicy.CanVerify(record.Expiresat, record.Isverified, record.Failedattempts, UtcNow, settings.Otp.MaxAttempts))
            {
                await unitOfWork.RollbackTransactionAsync();
                return false;
            }
            bool matches = EmailOtpPolicy.Matches(user.Userid, request.Token, record.Token, SigningKey);
            if (matches)
                record.Isverified = true;
            else record.Failedattempts++;
            await unitOfWork.CommitTransactionAsync();
            return matches;
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    /// <summary>Request a replacement email verification code subject to the resend limit.</summary>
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
            var latest = await unitOfWork.Users.GetLatestVerificationEmailAsync(user.Userid);
            if (latest?.Isverified == true)
            {
                await unitOfWork.RollbackTransactionAsync();
                return new ResendOtpResponse
                {
                    Code = "email_already_verified",
                    Message = "Email đã được xác thực. Hãy đăng nhập bằng email và mật khẩu đã đăng ký."
                };
            }
            if (latest != null && latest.Createdat.AddSeconds(settings.Otp.ResendCooldownSeconds) > UtcNow)
                throw new AppException($"Vui lòng chờ ít nhất {settings.Otp.ResendCooldownSeconds} giây trước khi gửi lại mã.", HttpStatusCode.TooManyRequests);
            emailSender.EnsureConfigured();
            code = EmailOtpPolicy.Generate();
            await unitOfWork.Users.AddVerificationEmailAsync(NewVerification(user, code));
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

    /// <summary>Return the OTP lifetime and resend cooldown after a request.</summary>
    ResendOtpResponse OtpReceipt() => new()
    {
        OtpLifetimeMinutes = settings.Otp.LifetimeMinutes,
        OtpResendCooldownSeconds = settings.Otp.ResendCooldownSeconds
    };

    /// <summary>Check the credentials and issue a session for an eligible account.</summary>
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user == null)
            return Failure("Email hoặc mật khẩu không chính xác.", "invalid_credentials");
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            if (PickleVerse.Multiplayer.RankedBotAccounts.Contains(user.Userid.ToString("N")) || !BCrypt.Net.BCrypt.Verify(request.Password, user.Passwordhash))
            { await unitOfWork.RollbackTransactionAsync(); return Failure("Email hoặc mật khẩu không chính xác.", "invalid_credentials"); }
            var rejected = await RejectIneligibleUserAsync(user);
            if (rejected != null) { await unitOfWork.RollbackTransactionAsync(); return rejected; }
            user.Authversion = checked(user.Authversion + 1);
            await unitOfWork.Users.RevokeAllRefreshTokensAsync(user.Userid);
            if (user.Role?.Rolename == "Player") await unitOfWork.Game.RecordLogin(user.Userid, UtcNow);
            var refresh = NewRefreshToken(user.Userid);
            await unitOfWork.Users.AddRefreshTokenAsync(refresh.Entity);
            await unitOfWork.CommitTransactionAsync();
            return await SignedInAsync(user, refresh.Raw);
        }
        catch { await unitOfWork.RollbackTransactionAsync(); throw; }
    }

    /// <summary>Check whether the account can sign in and return its failure response when ineligible.</summary>
    async Task<AuthResponse?> RejectIneligibleUserAsync(User user)
    {
        if (PickleVerse.Multiplayer.RankedBotAccounts.Contains(user.Userid.ToString("N")))
            return Failure("Tài khoản hệ thống không được đăng nhập.", "account_inactive");
        await ReconcileRestriction(user);
        var verification = await unitOfWork.Users.GetLatestVerificationEmailAsync(user.Userid);
        return verification?.Isverified != true
            ? Failure("Email chưa được xác thực. Hãy nhập OTP hoặc yêu cầu gửi lại mã.", "email_not_verified") : null;
    }

    /// <summary>Exchange an eligible refresh token for a renewed authentication session.</summary>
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
            var user = await unitOfWork.Users.GetByIdWithRoleAndProfileAsync(token.Userid);
            var rejected = user == null ? Failure("Không tìm thấy tài khoản.", "invalid_session") : await RejectIneligibleUserAsync(user);
            if (rejected != null)
            {
                await unitOfWork.RollbackTransactionAsync();
                return rejected;
            }
            var next = NewRefreshToken(token.Userid);
            await unitOfWork.Users.RevokeRefreshTokenAsync(token);
            await unitOfWork.Users.AddRefreshTokenAsync(next.Entity);
            await unitOfWork.CommitTransactionAsync();
            return await SignedInAsync(user!, next.Raw);
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    /// <summary>Revoke the requested login session while preserving a newer session for the same account.</summary>
    public async Task<bool> LogoutAsync(Guid userId, string refreshToken)
    {
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(userId);
            var token = await unitOfWork.Users.GetRefreshTokenAsync(HashRefreshToken(refreshToken));
            // A delayed logout from a replaced device cannot end the current login.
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

    /// <summary>Generate a new refresh token and prepare the hashed record for storage.</summary>
    (string Raw, Refreshtoken Entity) NewRefreshToken(Guid userId)
    {
        string raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return (raw, new Refreshtoken
        { Userid = userId, Tokenhash = HashRefreshToken(raw), Createdat = UtcNow, Expiresat = UtcNow.AddDays(settings.Authentication.RefreshTokenDays) });
    }

    /// <summary>Build the sign-in response with tokens, profile, and the account's permitted access scope.</summary>
    async Task<AuthResponse> SignedInAsync(User user, string refreshToken) => new()
    {
        Success = true,
        Message = user.Status == UserStatus.Active ? "Đăng nhập thành công." : "Tài khoản đang bị hạn chế. Bạn có thể xem quyết định và gửi khiếu nại.",
        AccessScope = user.Status == UserStatus.Active ? SessionScope.Game : SessionScope.Appeals,
        AccessToken = GenerateJwtToken(user),
        RefreshToken = refreshToken,
        Profile = await profiles.GetMyProfileAsync(user.Userid)
    };

    /// <summary>Issue an expiring access token with the player's identity, role, session version, and scope.</summary>
    string GenerateJwtToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Userid.ToString()), new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Status == UserStatus.Active ? user.Role?.Rolename ?? "Player" : "Restricted"),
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
