using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes expert review, simulated evidence, and dataset export operations.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/coaching")]
public sealed class ExpertReviewController(IExpertReviewService reviews) : ControllerBase
{
    Guid Actor => User.GetPlayerId();

    /// <summary>List a page of reviewable training sessions with an optional player filter.</summary>
    [HttpGet("sessions")]
    public Task<List<ReviewableTrainingSession>> Sessions([FromQuery] Guid? playerId, [FromQuery] int page = 1) => reviews.Sessions(playerId, page);

    /// <summary>List the simulated practice sessions available as examples.</summary>
    [HttpGet("demo-sessions")]
    public Task<List<CoachingDemoSession>> DemoSessions() => reviews.DemoSessions();

    /// <summary>Read the recorded shot evidence for a simulated practice session.</summary>
    [HttpGet("demo-sessions/{sessionId}")]
    public Task<CoachingDemoEvidence> DemoEvidence(string sessionId) => reviews.DemoEvidence(sessionId);

    /// <summary>Return the evidence collected for the specified training batch.</summary>
    [HttpGet("sessions/{batch:guid}")]
    public Task<ExpertSessionEvidence> Evidence(Guid batch) => reviews.Evidence(batch);

    /// <summary>Submit the authenticated expert's review for a training batch.</summary>
    [HttpPost("sessions/{batch:guid}/review")]
    public Task<ExpertReviewReceipt> Review(Guid batch, ExpertReviewRequest request) => reviews.Review(Actor, batch, request);

    /// <summary>Export the reviewed dataset used to train the skill-tier model.</summary>
    [HttpGet("dataset/tier"), API.OpenApi.FileResponse]
    public Task<IActionResult> TierDataset() => Dataset(true);

    /// <summary>Export the reviewed dataset used to calibrate technique error detection.</summary>
    [HttpGet("dataset/coaching"), API.OpenApi.FileResponse]
    public Task<IActionResult> CoachingDataset() => Dataset(false);

    /// <summary>Return the requested dataset as a JSON download and include its SHA-256 checksum header.</summary>
    async Task<IActionResult> Dataset(bool tierOnly)
    {
        var file = await reviews.Export(tierOnly);
        Response.Headers["X-Dataset-Sha256"] = file.Sha256;
        return File(file.Content, "application/json", file.Name);
    }
}
