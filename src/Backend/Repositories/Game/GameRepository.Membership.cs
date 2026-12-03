using Entities.DTOs;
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

    // Truy vấn chỉ đọc cho thống kê membership ở web admin.
    /// <summary>Count human player accounts used as the membership rate denominator.</summary>
    public Task<int> CountHumanPlayers() => HumanPlayers.CountAsync();

    /// <summary>Count distinct paying players and sum all-time paid revenue and granted Elite tokens.</summary>
    public async Task<(int Members, long RevenueVnd, long EliteTokens)> MembershipTotals()
    {
        var paid = db.MembershipOrders.AsNoTracking().Where(order => order.PaidAt != null);
        var members = await paid.Select(order => order.PlayerId).Distinct().CountAsync();
        var revenue = await paid.SumAsync(order => (long)order.AmountVnd);
        var tokens = await paid.SumAsync(order => (long)order.EliteTokenBonus);
        return (members, revenue, tokens);
    }

    /// <summary>Count membership orders created in the reporting window, grouped by status.</summary>
    public async Task<MembershipOrderCounts> MembershipOrderCounts(DateTime from, DateTime through)
    {
        var counts = await db.MembershipOrders.AsNoTracking()
            .Where(order => order.CreatedAt >= from && order.CreatedAt < through)
            .GroupBy(order => order.Status).Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);
        return new MembershipOrderCounts(counts.GetValueOrDefault(MembershipOrder.Pending), counts.GetValueOrDefault(MembershipOrder.Paid),
            counts.GetValueOrDefault(MembershipOrder.Cancelled), counts.GetValueOrDefault(MembershipOrder.Expired));
    }

    /// <summary>Read the payment and checkout timestamps of orders that touch the reporting window.</summary>
    public async Task<List<(DateTime CreatedAt, DateTime? PaidAt, int AmountVnd)>> MembershipActivity(DateTime from, DateTime through)
    {
        var rows = await db.MembershipOrders.AsNoTracking()
            .Where(order => (order.CreatedAt >= from && order.CreatedAt < through) || (order.PaidAt >= from && order.PaidAt < through))
            .Select(order => new { order.CreatedAt, order.PaidAt, order.AmountVnd })
            .ToListAsync();
        return rows.Select(row => (row.CreatedAt, row.PaidAt, row.AmountVnd)).ToList();
    }

    /// <summary>Read the first payment time of each player who became a member inside the reporting window.</summary>
    public Task<List<DateTime>> FirstPaymentsBetween(DateTime from, DateTime through) => db.MembershipOrders.AsNoTracking()
        .Where(order => order.PaidAt != null).GroupBy(order => order.PlayerId)
        .Select(g => g.Min(order => order.PaidAt!.Value))
        .Where(first => first >= from && first < through)
        .ToListAsync();

    /// <summary>Read the most recently paid membership orders with the buyer's player name.</summary>
    public Task<List<MembershipRecentPurchase>> RecentMembershipPurchases(int limit) =>
        (from order in db.MembershipOrders.AsNoTracking()
         where order.PaidAt != null
         join profile in db.Playerprofiles.AsNoTracking() on order.PlayerId equals profile.Userid
         orderby order.PaidAt descending
         select new MembershipRecentPurchase(order.OrderCode, order.PlayerId, profile.Playername, order.AmountVnd,
             order.EliteTokenBonus, order.PaidAt!.Value))
        .Take(limit).ToListAsync();
}
