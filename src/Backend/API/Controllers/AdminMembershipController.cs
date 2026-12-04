using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

// API thống kê membership cho web admin; chỉ đọc, chỉ dành cho Admin.
/// <summary>Exposes membership revenue, conversion, and growth statistics to administrators.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/membership")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminMembershipController(IMembershipStatisticsService statistics) : ControllerBase
{
    /// <summary>Return membership statistics for the supplied date range (UTC+7 days; defaults to the last 30 days).</summary>
    [HttpGet("statistics")]
    public Task<MembershipStatistics> Statistics([FromQuery] DateOnly? from, [FromQuery] DateOnly? to) => statistics.Read(from, to);
}
