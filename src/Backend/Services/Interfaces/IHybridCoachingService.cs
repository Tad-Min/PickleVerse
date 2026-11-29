using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Multiplayer;
using PickleVerse.Replays;
namespace Services.Interfaces;

public interface IHybridCoachingService
{
    /// <summary>Authorize a completed session's telemetry, persist its parts, and queue analysis when the batch is complete.</summary>
    Task<TelemetryReceipt> Ingest(Guid player, TelemetryBatch batch, bool trustedServer = false);
    /// <summary>Return the analysis and recommendation state for the player or a specified session.</summary>
    Task<CoachingSummary> Summary(Guid player, Guid? sessionId = null, string sessionType = "match");
    /// <summary>Map the current coaching recommendations into the legacy drill response.</summary>
    Task<Entities.DTOs.RecommendationResponse> LegacyRecommendation(Guid player);
    /// <summary>Assemble the AI request from stored shots, player history, and the applicable game catalog.</summary>
    Task<string> BuildRequest(Guid batch);
}
