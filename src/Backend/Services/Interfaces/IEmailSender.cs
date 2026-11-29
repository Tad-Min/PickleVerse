namespace Services.Interfaces;

public interface IEmailSender
{
    /// <summary>Validate the sender identity and SMTP authentication settings.</summary>
    void EnsureConfigured();
    /// <summary>Send the recipient an email containing the verification code.</summary>
    Task SendVerificationCodeAsync(string email, string code);
    /// <summary>Send the recipient an email containing the password reset code.</summary>
    Task SendPasswordResetCodeAsync(string email, string code) => SendVerificationCodeAsync(email, code);
}
