namespace Services.Configuration;

// Cấu hình PayOS được bind một lần lúc khởi động; không đọc IConfiguration trực tiếp trong gateway.
public sealed class PayOsSettings
{
    public bool Enabled { get; set; }
    public string ClientId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string ChecksumKey { get; set; } = "";
    public string ReturnUrl { get; set; } = "";
    public string CancelUrl { get; set; } = "";
    public int CheckoutLifetimeMinutes { get; set; } = 15;

    /// <summary>Validate the credentials, redirect URLs, and checkout lifetime when PayOS is enabled.</summary>
    public void Validate()
    {
        // Enabled=true -> bắt buộc credentials, HTTPS redirect URL và hạn checkout hợp lệ.
        if (!Enabled) return;
        if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ApiKey) || string.IsNullOrWhiteSpace(ChecksumKey))
            throw new InvalidOperationException("PayOs requires ClientId, ApiKey and ChecksumKey when enabled.");
        if (!IsHttpsUrl(ReturnUrl) || !IsHttpsUrl(CancelUrl))
            throw new InvalidOperationException("PayOs requires absolute HTTPS ReturnUrl and CancelUrl.");
        _ = CheckoutExpiresAt(DateTimeOffset.UtcNow);
    }

    /// <summary>Calculate the checkout expiration in UTC and verify that it fits the PayOS timestamp range.</summary>
    internal DateTime CheckoutExpiresAt(DateTimeOffset createdAt)
    {
        long expiration = createdAt.ToUnixTimeSeconds() + CheckoutLifetimeMinutes * 60L;
        if (CheckoutLifetimeMinutes <= 0 || expiration > int.MaxValue)
            throw new InvalidOperationException("PayOs:CheckoutLifetimeMinutes must be positive and keep the expiration within the PayOS timestamp range.");
        return DateTimeOffset.FromUnixTimeSeconds(expiration).UtcDateTime;
    }

    /// <summary>Check that a redirect URL is absolute HTTPS and has no embedded credentials or fragment.</summary>
    static bool IsHttpsUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0;
}
