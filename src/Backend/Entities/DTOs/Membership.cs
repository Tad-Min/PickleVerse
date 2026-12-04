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

// Thống kê membership cho web admin. Ngày được tính theo giờ Việt Nam (UTC+7).
/// <summary>Counts membership orders by status for the reporting period.</summary>
public sealed record MembershipOrderCounts(int Pending, int Paid, int Cancelled, int Expired)
{
    public int Total => Pending + Paid + Cancelled + Expired;
}
/// <summary>Contains new members, revenue, and checkouts created on one reporting day.</summary>
public sealed record MembershipDailyStat(DateOnly Day, int NewMembers, long RevenueVnd, int Checkouts);
/// <summary>Describes a recently paid membership order.</summary>
public sealed record MembershipRecentPurchase(long OrderCode, Guid PlayerId, string PlayerName, int AmountVnd, int EliteTokenBonus, DateTime PaidAt);
/// <summary>Contains all-time membership totals and the metrics for the requested reporting period.</summary>
public sealed record MembershipStatistics(
    DateOnly From,
    DateOnly To,
    int PriceVnd,
    int TotalPlayers,
    int TotalMembers,
    double MemberRate,
    long TotalRevenueVnd,
    long EliteTokensGranted,
    int PeriodNewMembers,
    long PeriodRevenueVnd,
    MembershipOrderCounts PeriodOrders,
    double? PeriodConversionRate,
    List<MembershipDailyStat> Daily,
    List<MembershipRecentPurchase> Recent);
