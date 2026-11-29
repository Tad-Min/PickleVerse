using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;
/// <summary>Exposes the summary and detailed reports for administrative analytics.</summary>
[ApiController,Authorize(Roles="Admin"),Route("api/Admin/analytics")]
public sealed class AnalyticsController(IAnalyticsService analytics):ControllerBase
{
    /// <summary>Return the administration summary for the supplied date range.</summary>
    [HttpGet("summary")]public Task<AdminAnalyticsResponse> Summary([FromQuery]DateOnly? from,[FromQuery]DateOnly? to)=>analytics.Summary(from,to);
    /// <summary>Return the technique error heatmap for the supplied date range.</summary>
    [HttpGet("error-heatmap")]public Task<List<AiTechniqueErrorHeatmapDto>> Errors([FromQuery]DateOnly? from,[FromQuery]DateOnly? to)=>analytics.Errors(from,to);
    /// <summary>Return the full administration analytics report for the supplied date range.</summary>
    [HttpGet("report")]public Task<AnalyticsReport> Report([FromQuery]DateOnly? from,[FromQuery]DateOnly? to)=>analytics.Report(from,to);
}
