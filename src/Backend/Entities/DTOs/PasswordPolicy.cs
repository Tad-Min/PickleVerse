using System.Text.RegularExpressions;

namespace Entities.DTOs;

public static class PasswordPolicy
{
    // Visible ASCII characters use one byte each. The upper bound fits bcrypt's input limit.
    public const string Pattern = @"\A(?=[\x21-\x7E]{0,71}[A-Za-z])(?=[\x21-\x7E]{0,71}[0-9])[\x21-\x7E]{6,72}\z";
    public const string Message = "Dùng 6–72 ký tự trên bàn phím tiếng Anh, trừ khoảng trắng. Cần ít nhất 1 chữ và 1 số.";

    public static bool IsValid(string? password) => password is not null && Regex.IsMatch(password, Pattern);
}
