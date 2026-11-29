using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Accepts activity sessions and checkpoints from authenticated clients.</summary>
[ApiController]
[Authorize]
[Route("api/Game/activity")]
public sealed class AppActivityController(IAppActivityService activity) : ControllerBase
{
    /// <summary>Open an app activity session and return its receipt before sign-in.</summary>
    [AllowAnonymous]
    [HttpPost("open")]
    public Task<AppActivityReceipt> OpenActivity(AppActivityRequest request) => activity.OpenActivity(request);

    /// <summary>Record a checkpoint against the signed-in player's activity session.</summary>
    [HttpPost("checkpoint")]
    public Task<AppActivityReceipt> Activity(AppActivityRequest request) =>
        activity.Activity(User.GetPlayerId(), request);
}
