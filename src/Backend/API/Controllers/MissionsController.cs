using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MissionsController : ControllerBase
    {
        private readonly IMissionService _missionService;
        private readonly Services.Interfaces.IOnlineGameService _game;

        /// <summary>Use the mission and game services to serve mission progress and reward claims.</summary>
        public MissionsController(IMissionService missionService, Services.Interfaces.IOnlineGameService game)
        {
            _missionService = missionService;
            _game = game;
        }

        /// <summary>Read the player's available missions, progress, and reward claim status.</summary>
        [HttpGet]
        public async Task<IActionResult> GetMyMissions()
        {
            var userId = User.GetPlayerIdOrEmpty();
            await _game.Read(userId);
            var missions = await _missionService.GetMyMissionsAsync(userId);
            return Ok(missions);
        }

        /// <summary>Claim a mission reward through the numeric ID used by legacy clients.</summary>
        [HttpPost("{missionId}/claim")]
        public async Task<IActionResult> ClaimReward(int missionId)
        {
            var userId = User.GetPlayerIdOrEmpty();
            return Ok(await _game.LegacyClaim(userId, missionId, false, Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N")));
        }
    }
}
