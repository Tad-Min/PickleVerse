using Entities.DTOs;

namespace Services.Interfaces;
public interface IAnalyticsService
{
    /// <summary>Read aggregate administration metrics for the requested reporting period.</summary>
    Task<AdminAnalyticsResponse> Summary(DateOnly? from=null,DateOnly? to=null);
    /// <summary>Read technique error counts within the requested reporting period.</summary>
    Task<List<AiTechniqueErrorHeatmapDto>> Errors(DateOnly? from=null,DateOnly? to=null);
    /// <summary>Build a daily analytics report with activity, retention, lesson usage, matchmaking, and technique errors.</summary>
    Task<AnalyticsReport> Report(DateOnly? from=null,DateOnly? to=null);
    /// <summary>Project the Redis matchmaking journal into persistent analytics and reconcile timed-out searches.</summary>
    Task ProjectMatchmaking();
}
