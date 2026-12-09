using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    // Nhóm endpoint đọc lịch sử/chi tiết trận đã hoàn tất và gửi tố cáo.
    // Khác với GameMatchesController (điều khiển trận đang tìm/chơi), controller này
    // chuyển truy vấn và quy tắc quyền cho IMatchService rồi trả DTO cho client.
    [ApiController]
    [Route("api/[controller]")]
    public class MatchesController : ControllerBase
    {
        private readonly IMatchService _matchService;

        /// <summary>Use the match service to read history and enforce reporting eligibility.</summary>
        public MatchesController(IMatchService matchService)
        {
            _matchService = matchService;
        }

        /// <summary>Return HTTP 410 for the retired client-reported match completion endpoint.</summary>
        [Authorize]
        [HttpPost("finish")]
        [Obsolete("Use a server-created match and its validated completion endpoint.")]
        public IActionResult FinishMatch([FromBody] FinishMatchRequest request)
        {
            return StatusCode(410, new { message = "API cho client tự ghi Elo đã ngừng sử dụng. Hãy hoàn tất trận đã được cấp mã qua api/Game." });
        }

        /// <summary>Read the player's completed matches with game wins and available replay links.</summary>
        [Authorize]
        [HttpGet("my-history")]
        public async Task<IActionResult> GetMyMatchHistory([FromQuery] int pageSize = 20)
        {
            // Player ID lấy từ JWT; service lấy các trận đã hoàn tất và tổng hợp score/Elo/replay.
            var userId = User.GetPlayerIdOrEmpty();
            var history = await _matchService.GetMyMatchHistoryAsync(userId, pageSize);
            return Ok(history);
        }

        /// <summary>Return the completed match details available to the signed-in player.</summary>
        [Authorize]
        [HttpGet("{id:guid}")]
        // Trả chi tiết theo góc nhìn player hiện tại; service tự xác nhận player thuộc trận.
        public Task<MatchDetail> Detail(Guid id) => _matchService.Detail(User.GetPlayerIdOrEmpty(), id);

        /// <summary>List the real players eligible to be reported from the caller's completed match.</summary>
        [Authorize]
        [HttpGet("{id:guid}/report-targets")]
        public Task<System.Collections.Generic.List<ReportTargetDto>> ReportTargets(Guid id) => _matchService.ReportTargets(User.GetPlayerIdOrEmpty(), id);

        [Authorize]
        [HttpGet("report-categories")]
        public Task<System.Collections.Generic.List<ReportCategoryDto>> ReportCategories() => _matchService.ReportCategories();

        /// <summary>Record a report about another eligible participant in a completed match.</summary>
        [Authorize]
        [HttpPost("report")]
        public async Task<IActionResult> ReportPlayer([FromBody] ReportPlayerRequest request)
        {
            // Service xác nhận trận và hai người đều đủ điều kiện, sau đó lưu tố cáo chờ moderation.
            var reporterId = User.GetPlayerIdOrEmpty();
            var success = await _matchService.ReportPlayerAsync(reporterId, request);
            if (!success)
                return BadRequest(new { message = "Gửi báo cáo tố cáo thất bại." });
            return Ok(new { message = "Đã gửi đơn tố cáo. Ban quản trị sẽ sớm xem xét bằng chứng!" });
        }
    }
}
