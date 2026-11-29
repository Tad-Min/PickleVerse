using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes administrator preview and execution of scoped progress resets.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/users/{player:guid}/progress-reset")]
public sealed class ProgressResetController(IProgressResetService resets) : ControllerBase
{
    /// <summary>Preview which progress records the requested reset would affect.</summary>
    [HttpPost("preview")] public Task<ProgressResetPreview> Preview(Guid player, ProgressResetSelection request) => resets.Preview(player, request);
    /// <summary>Execute the requested progress reset on behalf of the signed-in administrator.</summary>
    [HttpPost] public Task<ProgressResetReceipt> Reset(Guid player, ExecuteProgressReset request) => resets.Execute(User.GetPlayerId(), player, request);
}
