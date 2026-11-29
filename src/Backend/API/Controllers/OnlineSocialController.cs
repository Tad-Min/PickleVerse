using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes the game social directory and player relationship actions.</summary>
[ApiController]
[Authorize]
[Route("api/Game/social")]
public sealed class OnlineSocialController(IOnlineSocialService social) : ControllerBase
{
    Guid Player => User.GetPlayerId();
    /// <summary>Return a page of the player's social view with optional search text and an offset.</summary>
    [HttpGet]
    public Task<OnlineSocialPage> Read(string view = "friends", string? q = null, int offset = 0) => social.Read(Player, view, q, offset);
    /// <summary>Apply the requested social action and return confirmation.</summary>
    [HttpPost]
    public async Task<IActionResult> Act(SocialActionRequest request)
    {
        await social.Act(Player, request);
        return Ok(new { message = "Danh sách đã được cập nhật." });
    }
}
