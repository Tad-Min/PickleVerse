using System.Buffers.Binary;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Entities.DTOs;
using Entities.Exceptions;
using Entities.Models;
using Repositories.UnitOfWork;
using Services.Configuration;
using Services.Interfaces;

namespace Services.Implementations;

// Điều phối đơn membership: checkout -> đối soát trạng thái PayOS -> cấp entitlement/token.
// PayOS chỉ xác nhận giao dịch; MembershipOrder là nguồn trạng thái membership trong ứng dụng.
/// <summary>Coordinates membership orders, checkout, and verified payment processing.</summary>
public sealed class MembershipService(IUnitOfWork unit, IPayOsGateway payos, PayOsSettings settings, TimeProvider clock) : IMembershipService
{
    public const int PriceVnd = 49_000;
    public const int EliteTokenBonus = 3_000;
    public const string UnlockMessage = "Hãy mua gói thành viên để mở khóa tính năng này.";
    static readonly TimeSpan ReconcileInterval = TimeSpan.FromSeconds(10);
    DateTime Now => clock.GetUtcNow().UtcDateTime;
    /// <summary>Build the lock key used to serialize checkout for a player.</summary>
    static string CheckoutLock(Guid player) => $"membership-checkout:{player:N}";

    /// <summary>Check that all supplied players have active membership.</summary>
    public async Task Require(params Guid[] players)
    {
        // Gate dùng bởi lobby/match: mọi player trong danh sách phải có ít nhất một đơn đã thanh toán.
        var ids = players.Distinct().ToArray();
        if (await unit.Game.CountMembers(ids) != ids.Length) throw new ForbiddenException(UnlockMessage);
    }

    /// <summary>Return the player's current membership and eligible checkout offer.</summary>
    public async Task<MembershipOffer> Read(Guid player)
    {
        // Đọc local state; đơn Paid thắng ưu tiên so với đơn Pending.
        var order = await unit.Game.CurrentMembership(player);
        return order?.PaidAt != null ? Offer(true, null) : Offer(false, order);
    }

    /// <summary>Reuse an eligible payment order or create a new checkout for the player.</summary>
    public async Task<MembershipOffer> Checkout(Guid player, CancellationToken cancellation)
    {
        // Bước 1: mở transaction + khóa checkout riêng của player để không sinh hai đơn cùng lúc.
        if (!settings.Enabled) throw new AppException("Thanh toán PayOS hiện chưa khả dụng.", HttpStatusCode.ServiceUnavailable);
        await using var tx = await unit.Game.BeginTransactionAsync(cancellationToken: cancellation);
        // Only payment work uses this lock. Calls to PayOS do not hold the wallet/profile lock.
        await unit.Game.Lock(CheckoutLock(player));
        if (await unit.Game.HasMembership(player)) return Offer(true, null);
        var existing = await unit.Game.PendingMembership(player, tracking: true);
        if (existing != null)
        {
            // Đơn Pending còn hạn -> trả lại link cũ; hết hạn -> hỏi PayOS và chốt trạng thái trước khi tạo lại.
            if (existing.ExpiresAt > Now) return Offer(false, existing);
            var status = await payos.Read(existing.OrderCode, cancellation);
            await Apply(existing, status);
            await unit.SaveChangesAsync();
            await tx.CommitAsync(cancellation);
            // Make the observed provider state durable even if a new checkout fails.
            if (existing.Status == MembershipOrder.Paid) return Offer(true, null);
            if (existing.Status == MembershipOrder.Pending)
                throw new AppException("Đơn thanh toán trước đang được kiểm tra. Hãy thử lại sau.", HttpStatusCode.Conflict);
            return await Checkout(player, cancellation);
        }

        long orderCode;
        do
        {
            // Use the numeric range that remains exact in PayOS JSON and its checkout page.
            orderCode = (long)(BinaryPrimitives.ReadUInt64LittleEndian(RandomNumberGenerator.GetBytes(8)) & 0x000F_FFFF_FFFF_FFFFUL) + 1;
        } while (await unit.Game.MembershipOrderByCode(orderCode) != null);
        DateTime now = Now;
        DateTime expiresAt = settings.CheckoutExpiresAt(new DateTimeOffset(now));
        // Bước 2: PayOS tạo checkout; bước 3: lưu order/link vào PostgreSQL rồi trả URL cho client.
        var checkout = await payos.Create(orderCode, PriceVnd, expiresAt, cancellation);
        var order = new MembershipOrder
        {
            OrderCode = orderCode, PlayerId = player, PaymentLinkId = checkout.PaymentLinkId, CheckoutUrl = checkout.CheckoutUrl,
            AmountVnd = PriceVnd, EliteTokenBonus = EliteTokenBonus, CreatedAt = now, ExpiresAt = expiresAt
        };
        unit.Game.AddMembershipOrder(order);
        await unit.SaveChangesAsync();
        await tx.CommitAsync(cancellation);
        return Offer(false, order);
    }

    /// <summary>Reconcile the player's pending checkout with PayOS and return the latest membership state.</summary>
    public async Task<MembershipOffer> Refresh(Guid player, CancellationToken cancellation)
    {
        // Poll có throttle 10 giây/đơn để tránh gọi merchant API liên tục.
        if (!settings.Enabled) return await Read(player);
        var order = await unit.Game.PendingMembership(player);
        if (order != null && await unit.Game.ReserveMembershipCheck(order.OrderCode, Now, ReconcileInterval))
            await Reconcile(order, cancellation);
        return await Read(player);
    }

    /// <summary>Verify a PayOS payment notification and reconcile the referenced membership order.</summary>
    public async Task ReceiveWebhook(JsonElement body, CancellationToken cancellation)
    {
        // Webhook chỉ là tín hiệu để tra cứu; chữ ký hợp lệ xong vẫn đọc trạng thái đơn trực tiếp từ PayOS.
        var eventData = payos.VerifyWebhook(body);
        if (eventData == null) return;
        var order = await unit.Game.MembershipOrderByCode(eventData.OrderCode);
        // PayOS also sends a signed sample when the merchant registers the webhook.
        if (order == null || order.PaymentLinkId != eventData.PaymentLinkId || order.Status == MembershipOrder.Paid) return;
        await Reconcile(order, cancellation);
    }

    /// <summary>Refresh a pending membership order within the allowed remote-check interval.</summary>
    async Task Reconcile(MembershipOrder order, CancellationToken cancellation)
    {
        // Đọc trạng thái merchant trước; sau đó khóa checkout và áp dụng kết quả vào đơn đang được track.
        // A redirect or webhook alone is not a receipt. Check the merchant order.
        var status = await payos.Read(order.OrderCode, cancellation);
        await using var tx = await unit.Game.BeginTransactionAsync(cancellationToken: cancellation);
        await unit.Game.Lock(CheckoutLock(order.PlayerId));
        var tracked = await unit.Game.MembershipOrderByCode(order.OrderCode, tracking: true);
        if (tracked == null) return;
        await Apply(tracked, status);
        await unit.SaveChangesAsync();
        await tx.CommitAsync(cancellation);
    }

    /// <summary>Apply the verified payment state and grant membership once the order is paid.</summary>
    async Task Apply(MembershipOrder order, PayOsPayment payment)
    {
        // Chỉ khớp đúng order/link/số tiền và thanh toán đủ mới chuyển Paid/cấp bonus.
        if (order.Status == MembershipOrder.Paid) return;
        if (payment.OrderCode != order.OrderCode || payment.PaymentLinkId != order.PaymentLinkId || payment.Amount != order.AmountVnd)
            throw new AppException("PayOS trả về đơn hoặc số tiền không khớp.", HttpStatusCode.BadGateway);

        if (payment.Status == MembershipOrder.Paid)
        {
            if (payment.AmountPaid < order.AmountVnd || payment.AmountRemaining != 0)
                throw new AppException("PayOS chưa xác nhận đủ số tiền thanh toán.", HttpStatusCode.BadGateway);
            var profile = await unit.Game.LockProfile(order.PlayerId) ?? throw new NotFoundException("Không tìm thấy hồ sơ người chơi.");
            if (!await unit.Game.HasMembership(order.PlayerId))
            {
                var balance = (await unit.Game.Inventory(order.PlayerId)).elite;
                await unit.Game.SaveBalance(order.PlayerId, "ELITE TOKEN", checked((int)(balance + order.EliteTokenBonus)), balance,
                    $"membership:{order.OrderCode}", "lifetime-membership");
                profile.Revision++;
            }
            order.Status = MembershipOrder.Paid;
            order.PaidAt = Now;
        }
        else if (payment.Status is MembershipOrder.Cancelled or MembershipOrder.Expired)
        {
            if (payment.AmountPaid > 0)
                throw new AppException("PayOS ghi nhận đã chuyển một phần tiền. Hãy liên hệ hỗ trợ trước khi tạo đơn mới.", HttpStatusCode.Conflict);
            order.Status = payment.Status;
        }
    }

    /// <summary>Build the membership offer and payment details from the local order state.</summary>
    MembershipOffer Offer(bool active, MembershipOrder? order) => new(active, settings.Enabled, PriceVnd, EliteTokenBonus,
        order == null ? null : new(order.OrderCode, order.CheckoutUrl, order.ExpiresAt));
}
