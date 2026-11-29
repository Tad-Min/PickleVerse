using System;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IAuthService
    {
        /// <summary>Create the account, initialize the player profile, and issue an email verification code.</summary>
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        /// <summary>Verify an email address using the account's current one-time code.</summary>
        Task<bool> VerifyEmailAsync(VerifyEmailRequest request);
        /// <summary>Request a replacement email verification code subject to the resend limit.</summary>
        Task<ResendOtpResponse> ResendOtpAsync(ResendOtpRequest request);
        /// <summary>Check the credentials and issue a session for an eligible account.</summary>
        Task<AuthResponse> LoginAsync(LoginRequest request);
        /// <summary>Exchange an eligible refresh token for a renewed authentication session.</summary>
        Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request);
        /// <summary>Revoke the requested login session while preserving a newer session for the same account.</summary>
        Task<bool> LogoutAsync(Guid userId, string refreshToken);
        /// <summary>Request a password reset code with the same public response for known and unknown email addresses.</summary>
        Task<ResendOtpResponse> ForgotPasswordAsync(ForgotPasswordRequest request);
        /// <summary>Verify the one-time reset code, change the password, and revoke prior sessions.</summary>
        Task ResetPasswordAsync(ResetPasswordRequest request);
        /// <summary>Check that the authentication version and access scope still agree with the account state.</summary>
        Task<bool> ValidateSessionAsync(Guid userId, int version, string scope = "game");
    }
}
