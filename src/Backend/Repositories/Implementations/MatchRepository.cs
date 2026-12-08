using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repositories.Base;
using Repositories.Context;
using Repositories.Interfaces;

namespace Repositories.Implementations
{
    public class MatchRepository : GenericRepository<Gamematch>, IMatchRepository
    {
        // Repository này phục vụ API lịch sử/chi tiết/tố cáo trận đã hoàn tất;
        // service gọi interface, còn các Include/Where/OrderBy ở đây quyết định dữ liệu EF tải.
        /// <summary>Uses the supplied context to access match history, replay references, and reports.</summary>
        public MatchRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Load the requested match with the participant records needed by its callers.</summary>
        public async Task<Gamematch?> GetMatchByIdAsync(Guid matchId)
        {
            return await _context.Gamematches
                .Include(m => m.Gamematchplayers)
                    .ThenInclude(p => p.Player)
                .FirstOrDefaultAsync(m => m.Matchid == matchId && m.Status == MatchStatus.Finished && m.Endedat != null);
        }

        /// <summary>Read a player's completed match history within the requested limit.</summary>
        public async Task<List<Gamematch>> GetPlayerMatchesAsync(Guid playerId, int limit = 20)
        {
            return await _context.Gamematches
                .Include(m => m.Gamematchplayers).Include(m => m.Ratingledgers).Include(m => m.Matchscores).AsSplitQuery()
                .Where(m => m.Status == MatchStatus.Finished && m.Endedat != null && m.Gamematchplayers.Any(p => p.Playerid == playerId && p.Finalizedat != null))
                .Where(m => m.Status == MatchStatus.Finished && m.Endedat != null)
                .OrderByDescending(m => m.Endedat).ThenByDescending(m => m.Sequence)
                .Take(limit)
                .ToListAsync();
        }

        /// <summary>Read recent matches with the participant and score details needed for administration.</summary>
        public async Task<List<Gamematch>> GetRecentMatchesAsync(int limit = 50)
        {
            return await _context.Gamematches
                .Include(m => m.Gamematchplayers)
                    .ThenInclude(p => p.Player)
                .Include(m => m.Matchscores).AsSplitQuery()
                .Where(m => m.Status == MatchStatus.Finished && m.Endedat != null)
                .OrderByDescending(m => m.Endedat).ThenByDescending(m => m.Sequence)
                .Take(limit)
                .ToListAsync();
        }

        /// <summary>Track a new game match for persistence.</summary>
        public async Task AddMatchAsync(Gamematch match)
        {
            await _context.Gamematches.AddAsync(match);
        }

        /// <summary>Track a new participant seat for the match.</summary>
        public async Task AddParticipantAsync(Gamematchplayer participant)
        {
            await _context.Gamematchplayers.AddAsync(participant);
        }

        /// <summary>Find the replay index for the match.</summary>
        public async Task<Matchhistoryreplay?> GetTelemetryReplayAsync(Guid matchId)
        {
            return await _context.Matchhistoryreplays
                .FirstOrDefaultAsync(r => r.Matchid == matchId);
        }

        /// <summary>Track a new replay reference for the match.</summary>
        public async Task AddTelemetryReplayAsync(Matchhistoryreplay replay)
        {
            await _context.Matchhistoryreplays.AddAsync(replay);
        }

        /// <summary>Update the stored replay reference for the match.</summary>
        public Task UpdateTelemetryReplayAsync(Matchhistoryreplay replay)
        {
            _context.Matchhistoryreplays.Update(replay);
            return Task.CompletedTask;
        }

        /// <summary>Track a newly filed player report.</summary>
        public async Task AddReportAsync(Reportplayerinmatch report)
        {
            await _context.Reportplayerinmatches.AddAsync(report);
        }

        public Task<List<ReportCategory>> ReportCategoriesAsync() =>
            _context.Set<ReportCategory>().AsNoTracking().Where(category => !category.IsDelete)
                .OrderBy(category => category.SortOrder).ToListAsync();

        public Task<List<ReportCategory>> LockReportCategoriesAsync(int[] ids, string[] codes) =>
            _context.Set<ReportCategory>().FromSqlInterpolated($"""
                SELECT * FROM reportcategories
                WHERE NOT isdelete AND (id = ANY ({ids}) OR code = ANY ({codes}))
                ORDER BY id FOR SHARE
                """).ToListAsync();

        /// <summary>Read the player reports available for moderation.</summary>
        public async Task<List<Reportplayerinmatch>> GetReportsAsync(ReportStatus? status)
        {
            var query = _context.Reportplayerinmatches
                .Include(r => r.Reporter)
                .Include(r => r.Reportedplayer)
                .Include(r => r.Categories)
                .AsQueryable();

            if (status.HasValue)
            {
                var norm = status.Value;
                query = query.Where(r => r.Status == norm);
            }

            return await query.OrderByDescending(r => r.Createdat).ToListAsync();
        }

        /// <summary>Find a report by reporter, target player, and match.</summary>
        public async Task<Reportplayerinmatch?> GetReportAsync(Guid reporterId, Guid reportedPlayerId, Guid matchId)
        {
            return await _context.Reportplayerinmatches
                .Include(r => r.Reporter)
                .Include(r => r.Reportedplayer)
                .Include(r => r.Categories)
                .FirstOrDefaultAsync(r => r.Reporterid == reporterId && r.Reportedplayerid == reportedPlayerId && r.Matchid == matchId);
        }

        /// <summary>Update the decision and status of an existing player report.</summary>
        public Task UpdateReportAsync(Reportplayerinmatch report)
        {
            _context.Reportplayerinmatches.Update(report);
            return Task.CompletedTask;
        }
    }
}
