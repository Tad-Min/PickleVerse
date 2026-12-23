using API.Filters;
using Entities.DTOs;
using Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes moderation decisions and appeals for the affected player.</summary>
[ApiController, Authorize, AllowRestrictedSession, Route("api/Moderation")]
public sealed class ModerationController(IModerationService moderation) : ControllerBase
{
    Guid Player => User.GetPlayerId();
    /// <summary>List moderation decisions recorded against the signed-in account.</summary>
    [HttpGet("decisions")] public Task<List<UserSanction>> Decisions() => moderation.Sanctions(Player);
    /// <summary>List the signed-in account's sanction appeals.</summary>
    [HttpGet("appeals")] public Task<List<SanctionAppeal>> Appeals() => moderation.Appeals(Player);
    /// <summary>Submit the signed-in account's appeal for the sanction specified in the request.</summary>
    [HttpPost("appeals")] public Task<SanctionAppeal> Appeal(AppealRequest request) => moderation.SubmitAppeal(Player, request);
}

/// <summary>Exposes administrative sanctions, appeal reviews, and instructions to stop active matches.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin")]
public sealed class AdminModerationController(IModerationService moderation) : ControllerBase
{
    Guid Actor => User.GetPlayerId();
    /// <summary>List player sanctions for administration with an optional account filter.</summary>
    [HttpGet("sanctions")] public Task<List<AdminSanctionDto>> Sanctions([FromQuery] Guid? userId) => moderation.AdminSanctions(userId);
    /// <summary>List sanction appeals for administration with an optional account filter.</summary>
    [HttpGet("appeals")] public Task<List<AdminAppealDto>> Appeals([FromQuery] Guid? userId) => moderation.AdminAppeals(userId);
    /// <summary>Record the administrator's decision on the specified appeal.</summary>
    [HttpPost("appeals/{id:guid}/review")] public Task<SanctionAppeal> Review(Guid id, AppealReviewRequest request) => moderation.ReviewAppeal(Actor, id, request);
    /// <summary>Request that the Dedicated worker stop the specified match for the given reason.</summary>
    [HttpPost("matches/{match:guid}/stop")] public Task<DedicatedOperationRecord> Stop(Guid match, StopMatchRequest request) => moderation.StopMatch(Actor, match, request.Reason);
    /// <summary>Return the recorded stop operation for the specified match, if one exists.</summary>
    [HttpGet("matches/{match:guid}/stop")] public Task<DedicatedOperationRecord?> StopOperation(Guid match) => moderation.StopOperation(match);
}

/// <summary>Exposes live Dedicated match snapshots for authorized administrators.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/matches")]
public sealed class LiveMatchesController(IDedicatedServerService dedicated) : ControllerBase
{
    /// <summary>List the matches currently registered for live Dedicated monitoring.</summary>
    [HttpGet("live")] public Task<List<Entities.DTOs.LiveMatchDto>> Live() => dedicated.LiveMatches();
}
