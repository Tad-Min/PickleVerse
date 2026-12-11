using System.Diagnostics;
using System.Net;
using Entities.DTOs;
using Entities.Exceptions;
using Entities.Models;
using Services.Security;

namespace Services.Implementations;

public sealed partial class AuthService
{
    /// <summary>Middleware gọi hàm này trên request có JWT để so auth_version/scope với trạng thái user hiện tại.</summary>
    public async Task<bool> ValidateSessionAsync(Guid userId, int version, string scope = "game")
    {
        if (scope is not ("game" or "appeals") || PickleVerse.Multiplayer.RankedBotAccounts.Contains(userId.ToString("N"))) return false;
        await using var tx = await unitOfWork.Game.BeginTransactionAsync();
        await unitOfWork.Users.LockUserAsync(userId);
        var user = await unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) return false;
        await ReconcileRestriction(user);
        bool valid = user.Authversion == version && (scope == "game" ? user.Status == UserStatus.Active : user.Status != UserStatus.Active);
        await unitOfWork.SaveChangesAsync(); await tx.CommitAsync(); return valid;
    }

    /// <summary>Đồng bộ trạng thái hạn chế theo quyết định moderation; nếu đổi thì tăng auth_version và thu hồi refresh token.</summary>
    async Task ReconcileRestriction(User user)
    {
        if (!await unitOfWork.Game.HasSanctionHistory(user.Userid)) return;
        var status = await unitOfWork.Game.EffectiveRestriction(user.Userid, UtcNow);
        if (status == user.Status) return;
        user.Status = status; user.Authversion++;
        await unitOfWork.Users.RevokeAllRefreshTokensAsync(user.Userid);
    }

    /// <summary>Luồng quên mật khẩu: tạo challenge cho email đủ điều kiện, gửi OTP và luôn trả thông báo chung để tránh dò tài khoản.</summary>
    public async Task<ResendOtpResponse> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var started = Stopwatch.StartNew();
        emailSender.EnsureConfigured();
        try
        {
            var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
            if (user != null)
            {
                await unitOfWork.BeginTransactionAsync();
                try
                {
                    await unitOfWork.Users.LockUserAsync(user.Userid);
                    var prior = await unitOfWork.Users.GetEmailChallengeAsync(user.Userid, EmailChallengePurpose.ResetPassword);
                    if (Active(user) &&
                        (prior == null || prior.CreatedAt.AddSeconds(settings.Otp.ResendCooldownSeconds) <= UtcNow) &&
                        (user.IsVerified || await unitOfWork.Users.GetEmailChallengeAsync(user.Userid, EmailChallengePurpose.VerifyEmail) != null))
                    {
                        string code = EmailOtpPolicy.Generate();
                        await unitOfWork.Users.SaveEmailChallengeAsync(NewEmailChallenge(user.Userid, EmailChallengePurpose.ResetPassword, code));
                        await unitOfWork.CommitTransactionAsync();
                        // Production đưa email vào hàng đợi; thời gian SMTP không làm lộ email có đăng ký hay không.
                        if (recoveryMail != null) recoveryMail.TryEnqueue(user.Email, code);
                        else await emailSender.SendPasswordResetCodeAsync(user.Email, code);
                    }
                    else await unitOfWork.RollbackTransactionAsync();
                }
                catch { await unitOfWork.RollbackTransactionAsync(); throw; }
            }
            return new() { Code = "password_reset_requested", OtpLifetimeMinutes = settings.Otp.LifetimeMinutes,
                OtpResendCooldownSeconds = settings.Otp.ResendCooldownSeconds,
                Message = "Nếu email thuộc tài khoản đủ điều kiện, mã đặt lại mật khẩu sẽ được gửi. Hãy kiểm tra cả thư rác." };
        }
        finally
        {
            var remaining = TimeSpan.FromMilliseconds(300) - started.Elapsed;
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining);
        }
    }

    /// <summary>Luồng reset: xác minh OTP rồi đổi mật khẩu, xác thực email, tiêu thụ mã và thu hồi phiên cũ trong cùng giao dịch.</summary>
    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        if (!PasswordPolicy.IsValid(request.Password))
            throw new BadRequestException(PasswordPolicy.Message);
        if (request.Password != request.ConfirmPassword)
            throw new BadRequestException("Mật khẩu xác nhận chưa khớp.");
        var user = await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(request.Email));
        // Dùng chung lỗi cho challenge sai/hết hạn để không tiết lộ trạng thái tài khoản.
        static AppException Invalid() => new("Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.", HttpStatusCode.BadRequest);
        if (user == null) throw Invalid();
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await unitOfWork.Users.LockUserAsync(user.Userid);
            var challenge = await unitOfWork.Users.GetEmailChallengeAsync(user.Userid, EmailChallengePurpose.ResetPassword);
            if (!Active(user) || challenge == null || !EmailOtpPolicy.CanVerify(challenge, UtcNow, settings.Otp.MaxAttempts))
            { await unitOfWork.RollbackTransactionAsync(); throw Invalid(); }
            if (!EmailOtpPolicy.Matches(challenge, request.Token, SigningKey))
            {
                challenge.FailedAttempts++;
                await unitOfWork.CommitTransactionAsync();
                throw Invalid();
            }
            user.Passwordhash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            user.Authversion = checked(user.Authversion + 1);
            user.IsVerified = true;
            challenge.Consumed = true;
            await unitOfWork.Users.RevokeAllRefreshTokensAsync(user.Userid);
            await unitOfWork.CommitTransactionAsync();
        }
        catch { await unitOfWork.RollbackTransactionAsync(); throw; }
    }
}
