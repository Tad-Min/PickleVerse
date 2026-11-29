using System.Security.Cryptography;
using System.Text;

namespace Services.Security;

public static class EmailOtpPolicy
{
    /// <summary>Generate a random six-digit one-time email code.</summary>
    public static string Generate() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

    /// <summary>Compute the keyed verifier for the code and its owning account.</summary>
    public static string Hash(Guid userId, string code, string signingKey) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey),
            Encoding.UTF8.GetBytes($"email-otp:{userId:D}:{code}")));

    /// <summary>Compare the submitted code with the stored verifier using a fixed-time comparison.</summary>
    public static bool Matches(Guid userId, string code, string storedHash, string signingKey)
    {
        if (code.Length != 6 || code.Any(c => c < '0' || c > '9') || storedHash.Length != 64)
            return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(userId, code, signingKey)),
            Encoding.ASCII.GetBytes(storedHash));
    }

    /// <summary>Check that the OTP is unexpired, unused, and within its allowed number of attempts.</summary>
    public static bool CanVerify(DateTime expiresAt, bool verified, int failures, DateTime utcNow, int maxAttempts) =>
        !verified && failures < maxAttempts && expiresAt > utcNow;
}
