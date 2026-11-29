using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    [ApiController]
    [API.Filters.AllowRestrictedSession]
    [Route("api/[controller]")]
    [EnableRateLimiting("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        /// <summary>Use the authentication service for account registration and session endpoints.</summary>
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Handle account registration and return the result of the verification setup.</summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);
            if (!result.Success)
                return BadRequest(result);
            return Ok(result);
        }

        /// <summary>Handle a sign-in request and return the authentication result.</summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);
            if (!result.Success)
                return Unauthorized(result);
            return Ok(result);
        }

        /// <summary>Verify an email address using the account's current one-time code.</summary>
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request)
        {
            var success = await _authService.VerifyEmailAsync(request);
            if (!success)
                return BadRequest(new MessageResponse { Message = "Mã xác thực không hợp lệ hoặc đã hết hạn!" });
            return Ok(new MessageResponse { Message = "Xác thực email thành công! Tài khoản đã được kích hoạt." });
        }

        /// <summary>Exchange an eligible refresh token for a renewed authentication session.</summary>
        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            var result = await _authService.RefreshTokenAsync(request);
            if (!result.Success)
                return Unauthorized(result);
            return Ok(result);
        }

        /// <summary>Request a replacement email verification code subject to the resend limit.</summary>
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request)
        {
            return Ok(await _authService.ResendOtpAsync(request));
        }

        /// <summary>Confirm that the current authenticated session remains active.</summary>
        [Authorize]
        [DisableRateLimiting]
        [HttpGet("session")]
        public IActionResult Session() => Ok(new MessageResponse { Message = "Phiên đăng nhập đang hoạt động." });

        /// <summary>Revoke the requested login session while preserving a newer session for the same account.</summary>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
        {
            var userId = User.GetPlayerIdOrEmpty();
            await _authService.LogoutAsync(userId, request.RefreshToken);
            return Ok(new MessageResponse { Message = "Đăng xuất thành công." });
        }

        /// <summary>Request a password reset code with the same public response for known and unknown email addresses.</summary>
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request) => Ok(await _authService.ForgotPasswordAsync(request));

        /// <summary>Verify the one-time reset code, change the password, and revoke prior sessions.</summary>
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            await _authService.ResetPasswordAsync(request);
            return Ok(new MessageResponse { Message = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới." });
        }
    }
}
