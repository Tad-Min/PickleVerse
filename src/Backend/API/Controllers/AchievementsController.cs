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
    public class AchievementsController : ControllerBase
    {
        private readonly IAchievementService _achievementService;
        private readonly Services.Interfaces.IOnlineGameService _game;

        /// <summary>Use the achievement and game services to serve progress and reward claims.</summary>
        public AchievementsController(IAchievementService achievementService, Services.Interfaces.IOnlineGameService game)
        {
            _achievementService = achievementService;
            _game = game;
        }

        /// <summary>Read the player's achievement progress and reward claim status.</summary>
        [HttpGet]
        public async Task<IActionResult> GetMyAchievements()
        {
            var userId = User.GetPlayerIdOrEmpty();
            await _game.Read(userId);
            var list = await _achievementService.GetMyAchievementsAsync(userId);
            return Ok(list);
        }

        /// <summary>Claim an achievement reward through the numeric ID used by legacy clients.</summary>
        [HttpPost("{achievementId}/claim")]
        public async Task<IActionResult> ClaimReward(int achievementId)
        {
            var userId = User.GetPlayerIdOrEmpty();
            return Ok(await _game.LegacyClaim(userId, achievementId, true, Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N")));
        }
    }
}
