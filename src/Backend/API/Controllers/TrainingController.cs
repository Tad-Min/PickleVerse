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
    public class TrainingController : ControllerBase
    {
        private readonly ITrainingService _trainingService;
        private readonly IGameTrainingService _game;

        /// <summary>Use the training and game services to read the curriculum and record drill results.</summary>
        public TrainingController(ITrainingService trainingService, IGameTrainingService game)
        {
            _trainingService = trainingService;
            _game = game;
        }

        /// <summary>Return the player's training lessons through the legacy client response format.</summary>
        [Authorize]
        [HttpGet("lessons")]
        public async Task<IActionResult> GetLessons()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var lessons = await _game.LegacyLessons(userId);
            return Ok(lessons);
        }

        /// <summary>Return HTTP 410 for the retired direct drill-score submission endpoint.</summary>
        [Authorize]
        [HttpPost("submit-drill")]
        [Obsolete("Use api/Game/training/start, checkpoint and complete.")]
        public IActionResult SubmitDrill([FromBody] SubmitDrillRequest request)
        {
            return StatusCode(410, new { message = "API gửi điểm tự do đã được thay bằng api/Game/training/start, checkpoint và complete." });
        }
    }
}
