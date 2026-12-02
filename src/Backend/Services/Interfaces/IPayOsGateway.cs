using System.Text.Json;
using Entities.DTOs;

namespace Services.Interfaces;

// Ranh giới giữa nghiệp vụ membership và PayOS API: tạo link, đọc đơn, xác thực webhook.
public interface IPayOsGateway
{
    /// <summary>Create a signed PayOS payment link for the membership order.</summary>
    Task<PayOsCheckout> Create(long orderCode, int amount, DateTime expiresAt, CancellationToken cancellation);
    /// <summary>Query PayOS for the current status of a payment order.</summary>
    Task<PayOsPayment> Read(long orderCode, CancellationToken cancellation);
    /// <summary>Verify the PayOS webhook signature before reading the payment notification.</summary>
    PayOsNotification? VerifyWebhook(JsonElement body);
}
