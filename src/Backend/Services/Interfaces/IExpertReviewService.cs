using Entities.DTOs;

namespace Services.Interfaces;

public interface IExpertReviewService
{
    /// <summary>Page through reviewable training sessions, optionally filtered by player.</summary>
    Task<List<ReviewableTrainingSession>> Sessions(Guid? player, int page);
    /// <summary>Read a training session's captured shots and the latest expert review.</summary>
    Task<ExpertSessionEvidence> Evidence(Guid batch);
    /// <summary>Validate and save a versioned expert review for an eligible training session.</summary>
    Task<ExpertReviewReceipt> Review(Guid actor, Guid batch, ExpertReviewRequest request);
    /// <summary>Build the reviewed coaching dataset or its tier-label subset for download.</summary>
    Task<ExpertDatasetFile> Export(bool tierOnly);
    /// <summary>List the simulated practice sessions available as examples.</summary>
    Task<List<CoachingDemoSession>> DemoSessions();
    /// <summary>Read the recorded shot evidence for a simulated practice session.</summary>
    Task<CoachingDemoEvidence> DemoEvidence(string sessionId);
}
