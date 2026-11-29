using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IMatchService
    {
        /// <summary>Return HTTP 410 for the retired endpoint so clients submit through the authenticated match flow.</summary>
        Task<Guid> FinishMatchAsync(FinishMatchRequest request);
        /// <summary>Read the player's completed matches with game wins and available replay links.</summary>
        Task<List<MatchItemDto>> GetMyMatchHistoryAsync(Guid playerId, int take = 20);
        /// <summary>Record a report about another eligible participant in a completed match.</summary>
        Task<bool> ReportPlayerAsync(Guid reporterId, ReportPlayerRequest request);
        /// <summary>List the real players eligible to be reported from the caller's completed match.</summary>
        Task<List<ReportTargetDto>> ReportTargets(Guid player, Guid match);
        /// <summary>Read a completed match from the participant's perspective, including its roster and scores.</summary>
        Task<MatchDetail> Detail(Guid player, Guid match);
    }
}
