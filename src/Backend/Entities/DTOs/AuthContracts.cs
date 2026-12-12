using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Entities.Enums;

namespace Entities.DTOs;

public class RegisterRequest
{
    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [RegularExpression(PasswordPolicy.Pattern, ErrorMessage = PasswordPolicy.Message)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool IsMale { get; set; } = true;
}

public class LoginRequest
{
    public const string GameClient = "game";
    public const string AdminWebClient = "admin_web";

    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [RegularExpression(PasswordPolicy.Pattern, ErrorMessage = PasswordPolicy.Message)]
    public string Password { get; set; } = string.Empty;

    [RegularExpression(@"\A(?:" + GameClient + "|" + AdminWebClient + @")\z", ErrorMessage = "Loại ứng dụng đăng nhập không hợp lệ.")]
    public string? Client { get; set; }
}

public class VerifyEmailRequest
{
    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã xác thực gồm 6 chữ số.")]
    public string Token { get; set; } = string.Empty;
}

public class ResendOtpRequest
{
    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;
}

public class ResendOtpResponse
{
    public int OtpLifetimeMinutes { get; set; }
    public int OtpResendCooldownSeconds { get; set; }
    public string Code { get; set; } = "verification_requested";
    public string Message { get; set; } = "Nếu email thuộc tài khoản chưa xác thực, mã mới sẽ được gửi. Hãy kiểm tra cả mục thư rác.";
}

public class RefreshTokenRequest
{
    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class AuthResponse
{
    public SessionScope AccessScope { get; set; } = SessionScope.Game;
    public int OtpLifetimeMinutes { get; set; }
    public int OtpResendCooldownSeconds { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public PlayerProfileResponse? Profile { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminProfileResponse? AdminProfile { get; set; }
}
