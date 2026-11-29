using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;
using Services.Configuration;
using PickleVerse.Progression;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AiCoachingController : ControllerBase
    {
        private readonly IAiCoachingService _aiCoachingService;
        private readonly IHybridCoachingService _hybrid;
        private readonly HybridAiSettings _settings;

        /// <summary>Use the coaching services and feature settings to select the available analysis paths.</summary>
        public AiCoachingController(IAiCoachingService aiCoachingService, IHybridCoachingService hybrid, HybridAiSettings settings)
        {
            _aiCoachingService = aiCoachingService;
            _hybrid = hybrid;
            _settings = settings;
        }
        /// <summary>Accept an authenticated player's telemetry batch for hybrid coaching.</summary>
        [Authorize]
        [HttpPost("telemetry")]
        [RequestSizeLimit(1048576)]
        public async Task<IActionResult> Telemetry([FromBody] TelemetryBatch batch)
            => Accepted(await _hybrid.Ingest(User.GetPlayerIdOrEmpty(), batch));

        /// <summary>Return the player's coaching summary for the requested session or session type.</summary>
        [Authorize]
        [HttpGet("summary")]
        public async Task<IActionResult> Summary([FromQuery] Guid? sessionId = null, [FromQuery] string sessionType = "match") =>
            Ok(await _hybrid.Summary(User.GetPlayerIdOrEmpty(), sessionId, sessionType));

        /// <summary>Read the player's recorded mastery levels by technique.</summary>
        [Authorize]
        [HttpGet("mastery")]
        public async Task<IActionResult> GetMastery()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var list = await _aiCoachingService.GetMasteryStatusAsync(userId);
            return Ok(list);
        }

        /// <summary>Choose the hybrid or legacy recommendation service according to the coaching setting.</summary>
        [Authorize]
        [HttpGet("recommendation")]
        public async Task<IActionResult> GetRecommendation()
        {
            var userId = User.GetPlayerIdOrEmpty();
            if (_settings.CoachingEnabled) return Ok(await _hybrid.LegacyRecommendation(userId));
            var rec = await _aiCoachingService.GetRecommendedDrillsAsync(userId);
            return Ok(rec);
        }

        /// <summary>Record a legacy technique error when hybrid telemetry is disabled and return HTTP 410 otherwise.</summary>
        [Authorize]
        [HttpPost("log-error")]
        public async Task<IActionResult> LogTechniqueError([FromBody] LogTechniqueErrorRequest request)
        {
            if (_settings.IngestEnabled || _settings.CoachingEnabled || _settings.DispatcherEnabled)
                return StatusCode(410, new { message = "Lỗi kỹ thuật được phân tích từ telemetry của phiên đã xác nhận.", code = "hybrid_telemetry_required" });
            var userId = User.GetPlayerIdOrEmpty();
            var success = await _aiCoachingService.LogTechniqueErrorAsync(userId, request);
            if (!success)
                return BadRequest(new { message = "Ghi nhận lỗi thất bại." });
            return Ok(new { message = "Ghi nhận lỗi kỹ thuật thành công!" });
        }
    }
}
