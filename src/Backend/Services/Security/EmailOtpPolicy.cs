using System.Security.Cryptography;
using System.Text;
using Entities.Models;

namespace Services.Security;

public static class EmailOtpPolicy
{
    /// <summary>Generate a random six-digit one-time email code.</summary>
    public static string Generate() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

    /// <summary>Bind the OTP hash to the account, purpose, and issuance.</summary>
    public static string Hash(EmailChallenge challenge, string code, string signingKey) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey),
            Encoding.UTF8.GetBytes($"email-otp:{challenge.UserId:D}:{StatusWire.Format(challenge.Purpose)}:{challenge.ChallengeId:D}:{code}")));

    /// <summary>Compare the submitted code with the stored verifier using a fixed-time comparison.</summary>
    public static bool Matches(EmailChallenge challenge, string code, string signingKey)
    {
        if (code.Length != 6 || !code.All(char.IsAsciiDigit) || challenge.TokenHash.Length != 64)
            return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(challenge, code, signingKey)),
            Encoding.ASCII.GetBytes(challenge.TokenHash));
    }

    /// <summary>Check whether the challenge is unused, unexpired and within its failed attempt limit.</summary>
    public static bool CanVerify(EmailChallenge challenge, DateTime utcNow, int maxAttempts) =>
        !challenge.Consumed && challenge.FailedAttempts < maxAttempts && challenge.ExpiresAt > utcNow;
}
