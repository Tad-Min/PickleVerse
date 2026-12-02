namespace Entities.DTOs;

// Contract đi qua API ↔ MembershipService ↔ PayOsGateway; phân biệt offer của client
// với dữ liệu checkout/payment/notification từ merchant.
/// <summary>Contains the order code, checkout URL, and expiry for a pending membership payment.</summary>
public sealed record MembershipCheckout(long OrderCode, string CheckoutUrl, DateTime ExpiresAt);
/// <summary>Contains the member's current status, price, benefit, and any pending checkout.</summary>
public sealed record MembershipOffer(bool Active, bool CheckoutEnabled, int PriceVnd, int EliteTokenBonus,
    MembershipCheckout? PendingCheckout);

/// <summary>Contains the payment link identifier and checkout URL returned by PayOS.</summary>
public sealed record PayOsCheckout(string PaymentLinkId, string CheckoutUrl);
/// <summary>Contains the order, amounts, and payment status returned by PayOS.</summary>
public sealed record PayOsPayment(long OrderCode, string PaymentLinkId, int Amount, int AmountPaid, int AmountRemaining, string Status);
/// <summary>Identifies the order and payment link in an accepted PayOS notification.</summary>
public sealed record PayOsNotification(long OrderCode, string PaymentLinkId);
