using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    // Cửa vào HTTP cho các luồng tài khoản. Controller nhận DTO từ client,
    // chuyển xử lý nghiệp vụ sang IAuthService rồi trả kết quả theo HTTP status.
    // Việc kiểm tra dữ liệu, transaction và cập nhật database nằm trong service.
    [ApiController]
    [API.Filters.AllowRestrictedSession]
    [Route("api/[controller]")]
    [EnableRateLimiting("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        /// <summary>Nhận service xử lý đăng ký tài khoản và các endpoint phiên đăng nhập.</summary>
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>POST /api/auth/register: tạo tài khoản/profile, gửi OTP và trả về trạng thái cần xác thực email.</summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            // Gọi AuthService.RegisterAsync; lỗi đăng ký thành 400, còn đăng ký hợp lệ trả 200
            // kèm thông tin OTP để client hướng người dùng sang bước verify-email.
            var result = await _authService.RegisterAsync(request);
            if (!result.Success)
                return BadRequest(result);
            return Ok(result);
        }

        /// <summary>POST /api/auth/login: xác minh thông tin đăng nhập và trả về kết quả cấp phiên.</summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Service kiểm tra mật khẩu/trạng thái tài khoản rồi tạo JWT và refresh token.
            // Nếu không cấp được phiên, controller chuyển kết quả đó thành HTTP 401.
            var result = await _authService.LoginAsync(request);
            if (!result.Success)
                return Unauthorized(result);
            return Ok(result);
        }

        /// <summary>POST /api/auth/verify-email: đối chiếu OTP và kích hoạt trạng thái xác thực email.</summary>
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request)
        {
            // Service cập nhật bản ghi OTP; endpoint chỉ chuyển true/false thành thông báo cho client.
            var success = await _authService.VerifyEmailAsync(request);
            if (!success)
                return BadRequest(new MessageResponse { Message = "Mã xác thực không hợp lệ hoặc đã hết hạn!" });
            return Ok(new MessageResponse { Message = "Xác thực email thành công! Tài khoản đã được kích hoạt." });
        }

        /// <summary>POST /api/auth/refresh-token: đổi refresh token hợp lệ lấy phiên đăng nhập mới.</summary>
        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            // Refresh token cũ được xoay vòng trong service. Token sai/hết hạn trả HTTP 401;
            // thành công trả JWT và refresh token mới để client tiếp tục gọi API.
            var result = await _authService.RefreshTokenAsync(request);
            if (!result.Success)
                return Unauthorized(result);
            return Ok(result);
        }

        /// <summary>POST /api/auth/resend-otp: yêu cầu gửi lại mã xác thực email theo giới hạn thời gian.</summary>
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request)
        {
            // Service tạo/lưu OTP mới, áp dụng cooldown rồi chuyển mã đến email người dùng.
            return Ok(await _authService.ResendOtpAsync(request));
        }

        /// <summary>GET /api/auth/session: xác nhận phiên hiện tại còn hợp lệ sau khi JWT middleware kiểm tra token.</summary>
        [Authorize]
        [DisableRateLimiting]
        [HttpGet("session")]
        public IActionResult Session() => Ok(new MessageResponse { Message = "Phiên đăng nhập đang hoạt động." });

        /// <summary>POST /api/auth/logout: thu hồi phiên gắn với refresh token của tài khoản đang đăng nhập.</summary>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
        {
            // ID lấy từ danh tính đã xác thực trong JWT, không lấy từ body client gửi lên.
            // Service đối chiếu ID với refresh token rồi thu hồi phiên; endpoint trả thông báo hoàn tất.
            var userId = User.GetPlayerIdOrEmpty();
            await _authService.LogoutAsync(userId, request.RefreshToken);
            return Ok(new MessageResponse { Message = "Đăng xuất thành công." });
        }

        /// <summary>POST /api/auth/forgot-password: yêu cầu mã đặt lại với phản hồi chung để không làm lộ email có tài khoản.</summary>
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request) => Ok(await _authService.ForgotPasswordAsync(request));

        /// <summary>POST /api/auth/reset-password: xác minh mã, đổi mật khẩu và kết thúc các phiên cũ.</summary>
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            // Nếu service hoàn tất cập nhật thì trả thông báo thành công; lỗi OTP/mật khẩu
            // được bộ xử lý exception tập trung ánh xạ thành HTTP response tương ứng.
            await _authService.ResetPasswordAsync(request);
            return Ok(new MessageResponse { Message = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới." });
        }
    }
}
