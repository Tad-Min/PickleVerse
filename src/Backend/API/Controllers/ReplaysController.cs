using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReplaysController : ControllerBase
    {
        private readonly IMatchReplayService _replayService;

        /// <summary>Use the shared replay service for the legacy replay endpoints.</summary>
        public ReplaysController(IMatchReplayService replayService)
        {
            _replayService = replayService;
        }

        /// <summary>Return HTTP 410 for the retired whole-replay upload endpoint.</summary>
        [Authorize]
        [HttpPost("save")]
        [Obsolete("Use authenticated, chunked api/Game/replays endpoints.")]
        public IActionResult SaveReplay([FromBody] SaveReplayRequest request)
        {
            return StatusCode(410, new { message = "Hãy dùng api/Game/replays để lưu replay chung của trận theo từng chunk." });
        }

        /// <summary>Download the authorized match replay manifest as a named JSON file.</summary>
        [HttpGet("{matchId}")]
        [Authorize]
        [API.OpenApi.FileResponse]
        public async Task<IActionResult> GetReplay(Guid matchId)
        {
            var player = User.GetPlayerId();
            var replay = await _replayService.Read(player, matchId, User.IsInRole("Admin"));
            return File(Encoding.UTF8.GetBytes(GameJson.Write(replay)), "application/json", $"replay-{matchId:N}.json");
        }
    }
}
