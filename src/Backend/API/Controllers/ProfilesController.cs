using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProfilesController : ControllerBase
    {
        private readonly IProfileService _profileService;

        /// <summary>Use the profile service for profile endpoints and leaderboard queries.</summary>
        public ProfilesController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        /// <summary>Read the current player's profile.</summary>
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var profile = await _profileService.GetMyProfileAsync(userId);
            if (profile == null)
                return NotFound(new { message = "Không tìm thấy hồ sơ người chơi." });
            return Ok(profile);
        }

        /// <summary>Read a player profile by its account UUID.</summary>
        [HttpGet("{playerId}")]
        public async Task<IActionResult> GetProfileById(Guid playerId)
        {
            var profile = await _profileService.GetProfileByIdAsync(playerId);
            if (profile == null)
                return NotFound(new { message = "Không tìm thấy hồ sơ người chơi." });
            return Ok(profile);
        }

        /// <summary>Update the authenticated player's profile.</summary>
        [Authorize]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            var userId = User.GetPlayerIdOrEmpty();
            var success = await _profileService.UpdateProfileAsync(userId, request);
            if (!success)
                return BadRequest(new { message = "Cập nhật hồ sơ thất bại." });
            return Ok(new { message = "Cập nhật hồ sơ thành công." });
        }

        /// <summary>Return HTTP 410 for the retired playtime update endpoint.</summary>
        [Authorize]
        [HttpPost("sync-time")]
        public IActionResult SyncTime([FromBody] SyncTimeRequest request)
        {
            return StatusCode(410, new { message = "Dùng api/Game/activity/open và activity/checkpoint để đồng bộ phiên mở app, tránh cộng thời gian trùng." });
        }

        /// <summary>Read the highest-ranked players from the leaderboard.</summary>
        [HttpGet("leaderboard")]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int top = 50)
        {
            var list = await _profileService.GetLeaderboardAsync(top);
            return Ok(list);
        }
    }
}
