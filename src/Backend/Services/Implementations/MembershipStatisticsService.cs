using Entities.DTOs;
using Entities.Exceptions;
using Repositories.UnitOfWork;
using Services.Interfaces;

namespace Services.Implementations;

// Tổng hợp thống kê membership cho web admin từ MembershipOrders.
// Membership là gói mua một lần: đơn có PaidAt là người chơi đã được cấp quyền.
/// <summary>Builds membership revenue, conversion, and growth statistics for administrators.</summary>
public sealed class MembershipStatisticsService(IUnitOfWork unit, TimeProvider clock) : IMembershipStatisticsService
{
    const int DefaultDays = 30;
    const int MaxDays = 366;
    const int RecentLimit = 10;
    static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime + VietnamOffset);
    /// <summary>Convert the start of a calendar day in UTC+7 to its UTC boundary.</summary>
    static DateTime Utc(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - VietnamOffset;
    /// <summary>Return the UTC+7 calendar day of a UTC timestamp.</summary>
    static DateOnly Day(DateTime utc) => DateOnly.FromDateTime(utc + VietnamOffset);

    /// <summary>Return all-time membership totals and the metrics for the requested date range (UTC+7 days).</summary>
    public async Task<MembershipStatistics> Read(DateOnly? from, DateOnly? to)
    {
        var end = to ?? Today;
        var start = from ?? end.AddDays(-(DefaultDays - 1));
        if (start > end || end > Today || end.DayNumber - start.DayNumber + 1 > MaxDays)
            throw new BadRequestException("Khoảng ngày thống kê không hợp lệ.");

        var since = Utc(start);
        var through = Utc(end.AddDays(1));
        var players = await unit.Game.CountHumanPlayers();
        var (members, revenue, tokens) = await unit.Game.MembershipTotals();
        var orders = await unit.Game.MembershipOrderCounts(since, through);
        var activity = await unit.Game.MembershipActivity(since, through);
        var firstPayments = await unit.Game.FirstPaymentsBetween(since, through);
        var recent = await unit.Game.RecentMembershipPurchases(RecentLimit);

        // Gom theo ngày UTC+7 trong bộ nhớ: số đơn membership nhỏ và cách này tránh lệch múi giờ của DB.
        var newMembers = firstPayments.GroupBy(Day).ToDictionary(g => g.Key, g => g.Count());
        var revenueByDay = activity.Where(x => x.PaidAt >= since && x.PaidAt < through)
            .GroupBy(x => Day(x.PaidAt!.Value)).ToDictionary(g => g.Key, g => g.Sum(x => (long)x.AmountVnd));
        var checkouts = activity.Where(x => x.CreatedAt >= since && x.CreatedAt < through)
            .GroupBy(x => Day(x.CreatedAt)).ToDictionary(g => g.Key, g => g.Count());
        var daily = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(i => start.AddDays(i))
            .Select(day => new MembershipDailyStat(day, newMembers.GetValueOrDefault(day), revenueByDay.GetValueOrDefault(day),
                checkouts.GetValueOrDefault(day)))
            .ToList();

        return new MembershipStatistics(start, end, MembershipService.PriceVnd, players, members,
            players == 0 ? 0 : (double)members / players, revenue, tokens,
            firstPayments.Count, revenueByDay.Values.Sum(), orders,
            orders.Total == 0 ? null : (double)orders.Paid / orders.Total,
            daily, recent);
    }
}
