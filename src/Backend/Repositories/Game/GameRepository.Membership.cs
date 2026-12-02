using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    // Truy vấn EF của entitlement/order: service dùng để đọc trạng thái, khóa/định danh đơn
    // và lưu lịch sử đối soát; membership không nằm trong cờ client tự gửi lên.
    /// <summary>Check whether the player has a paid membership order.</summary>
    public Task<bool> HasMembership(Guid player) =>
        db.MembershipOrders.AnyAsync(order => order.PlayerId == player && order.PaidAt != null);

    /// <summary>Count distinct players in the supplied roster who have paid membership orders.</summary>
    public Task<int> CountMembers(Guid[] players) => db.MembershipOrders
        .Where(order => players.Contains(order.PlayerId) && order.PaidAt != null)
        .Select(order => order.PlayerId).Distinct().CountAsync();

    /// <summary>Read the player's paid membership order or fall back to an order awaiting payment.</summary>
    public Task<MembershipOrder?> CurrentMembership(Guid player) => db.MembershipOrders.AsNoTracking()
        .Where(order => order.PlayerId == player && (order.PaidAt != null || order.Status == MembershipOrder.Pending))
        .OrderByDescending(order => order.PaidAt != null)
        .FirstOrDefaultAsync();

    /// <summary>Find the player's unpaid membership order.</summary>
    public Task<MembershipOrder?> PendingMembership(Guid player, bool tracking = false) =>
        (tracking ? db.MembershipOrders : db.MembershipOrders.AsNoTracking())
            .SingleOrDefaultAsync(order => order.PlayerId == player && order.Status == MembershipOrder.Pending);

    /// <summary>Find the membership order by its checkout code.</summary>
    public Task<MembershipOrder?> MembershipOrderByCode(long code, bool tracking = false) =>
        (tracking ? db.MembershipOrders : db.MembershipOrders.AsNoTracking()).SingleOrDefaultAsync(order => order.OrderCode == code);

    /// <summary>Track a new membership order for persistence.</summary>
    public void AddMembershipOrder(MembershipOrder order) => db.MembershipOrders.Add(order);

    /// <summary>Reserve a payment reconciliation attempt according to the order's throttle.</summary>
    public async Task<bool> ReserveMembershipCheck(long code, DateTime now, TimeSpan interval)
    {
        // UPDATE có điều kiện chỉ cho một request giành quyền gọi PayOS trong mỗi khoảng throttle.
        var cutoff = now - interval;
        return await db.MembershipOrders.Where(order => order.OrderCode == code && order.Status == MembershipOrder.Pending &&
            (order.LastCheckedAt == null || order.LastCheckedAt <= cutoff))
            .ExecuteUpdateAsync(update => update.SetProperty(order => order.LastCheckedAt, now)) == 1;
    }
}
