using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IMatchRepository : IGenericRepository<Gamematch>
    {
        /// <summary>Load the requested match with the participant records needed by its callers.</summary>
        Task<Gamematch?> GetMatchByIdAsync(Guid matchId);
        /// <summary>Read a player's completed match history within the requested limit.</summary>
        Task<List<Gamematch>> GetPlayerMatchesAsync(Guid playerId, int limit = 20);
        /// <summary>Read recent matches with the participant and score details needed for administration.</summary>
        Task<List<Gamematch>> GetRecentMatchesAsync(int limit = 50);
        /// <summary>Track a new game match for persistence.</summary>
        Task AddMatchAsync(Gamematch match);
        /// <summary>Track a new participant seat for the match.</summary>
        Task AddParticipantAsync(Gamematchplayer participant);
        /// <summary>Find the replay index for the match.</summary>
        Task<Matchhistoryreplay?> GetTelemetryReplayAsync(Guid matchId);
        /// <summary>Track a new replay reference for the match.</summary>
        Task AddTelemetryReplayAsync(Matchhistoryreplay replay);
        /// <summary>Update the stored replay reference for the match.</summary>
        Task UpdateTelemetryReplayAsync(Matchhistoryreplay replay);
        /// <summary>Track a newly filed player report.</summary>
        Task AddReportAsync(Reportplayerinmatch report);
        Task<List<ReportCategory>> ReportCategoriesAsync();
        Task<List<ReportCategory>> LockReportCategoriesAsync(int[] ids, string[] codes);
        /// <summary>Read the player reports available for moderation.</summary>
        Task<List<Reportplayerinmatch>> GetReportsAsync(ReportStatus? status);
        /// <summary>Find a report by reporter, target player, and match.</summary>
        Task<Reportplayerinmatch?> GetReportAsync(Guid reporterId, Guid reportedPlayerId, Guid matchId);
        /// <summary>Update the decision and status of an existing player report.</summary>
        Task UpdateReportAsync(Reportplayerinmatch report);
    }
}
