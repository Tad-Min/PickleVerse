using Entities.DTOs;

namespace Services.Interfaces;

// Service contract cho thống kê membership ở web admin (chỉ đọc).
public interface IMembershipStatisticsService
{
    /// <summary>Return all-time membership totals and the metrics for the requested date range (UTC+7 days).</summary>
    Task<MembershipStatistics> Read(DateOnly? from, DateOnly? to);
}
