using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.UnitOfWork;
using Entities.DTOs;
using Services.Interfaces;
using Entities.Game;
using Entities.Exceptions;
using PickleVerse.Multiplayer;
using PickleVerse.Progression;
using Repositories.Game;

namespace Services.Implementations
{
    public class MatchService : IMatchService
    {
        private readonly IUnitOfWork _unitOfWork;

        // Luồng đọc lịch sử/chi tiết/tố cáo tách khỏi luồng gameplay: service kiểm tra quyền
        // tham gia và quy tắc báo cáo, gọi repository lấy dữ liệu rồi dựng DTO trả về API.
        /// <summary>Builds participant match history and applies player reporting rules.</summary>
        public MatchService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Return HTTP 410 for the retired endpoint so clients submit through the authenticated match flow.</summary>
        public Task<Guid> FinishMatchAsync(FinishMatchRequest request)
            => throw new Entities.Exceptions.AppException("Dùng API trận đấu đã xác thực để hoàn tất trận.", System.Net.HttpStatusCode.Gone);

        /// <summary>Read the player's completed matches with game wins and available replay links.</summary>
        public async Task<List<MatchItemDto>> GetMyMatchHistoryAsync(Guid playerId, int take = 20)
        {
            // Repository chỉ trả các trận đã hoàn tất của player; bên dưới gắn tổng game thắng,
            // Elo thay đổi và replay URL để controller trả danh sách lịch sử.
            var matches = await _unitOfWork.Matches.GetPlayerMatchesAsync(playerId, take);

            var result = new List<MatchItemDto>();
            foreach (var m in matches)
            {
                var replay = await _unitOfWork.Matches.GetTelemetryReplayAsync(m.Matchid);
                var participant = m.Gamematchplayers.FirstOrDefault(p => p.Playerid == playerId);
                var score = Repositories.Game.MatchScoreStore.GameWins(m.Matchscores);

                result.Add(new MatchItemDto
                {
                    MatchId = m.Matchid,
                    MatchType = m.Kind,
                    TeamAScore = score.teamA,
                    TeamBScore = score.teamB,
                    CreatedAt = m.Endedat!.Value,
                    IsWinner = participant?.Outcome == "WIN",
                    ReceivedElo = m.Ratingledgers.SingleOrDefault(r => r.Playerid == playerId)?.Delta ?? 0,
                    ReplayUrl = replay == null ? null : $"/api/Replays/{m.Matchid}"
                });
            }

            return result;
        }

        /// <summary>List the real players eligible to be reported from the caller's completed match.</summary>
        public async Task<List<ReportTargetDto>> ReportTargets(Guid player, Guid id)
        {
            var match = await _unitOfWork.Matches.GetMatchByIdAsync(id);
            if (match == null || !match.Gamematchplayers.Any(p => p.Playerid == player && p.Finalizedat != null))
                throw new Entities.Exceptions.NotFoundException("Không tìm thấy trận đã hoàn tất của bạn.");
            return match.Gamematchplayers.Where(p => CanReport(player, p))
                .Select(p => new ReportTargetDto { PlayerId = p.Playerid, PlayerName = p.Player.Playername, Team = p.Team }).ToList();
        }

        /// <summary>Check whether the viewer can report the specified participant.</summary>
        static bool CanReport(Guid viewer, Gamematchplayer seat) => seat.Playerid != viewer && seat.Finalizedat != null
            && !RankedBotAccounts.Contains(seat.Playerid.ToString("N"));

        /// <summary>Read a completed match from the participant's perspective, including its roster and scores.</summary>
        public async Task<MatchDetail> Detail(Guid player, Guid id)
        {
            // Chỉ participant đã finalize mới xem được chi tiết. Từ các quan hệ đã load,
            // service dựng score từng game, phân tích coaching và trạng thái tag cho mỗi player.
            var match = await _unitOfWork.Game.Match(m => m.Matchid == id && m.Status == Entities.Enums.MatchStatus.Finished
                && m.Gamematchplayers.Any(seat => seat.Playerid == player && seat.Finalizedat != null))
                ?? throw new NotFoundException("Không tìm thấy trận đã hoàn tất của bạn.");
            var analyses = (await _unitOfWork.Game.MatchAnalyses(id)).ToDictionary(row => row.PlayerId);
            var games = match.Matchscores.OrderBy(score => score.Gamenumber)
                .Select(score => new MatchDetailGame(score.Gamenumber, score.Teamascore, score.Teambscore,
                    score.Completed, score.Teamastartside)).ToList();
            var players = match.Gamematchplayers.OrderBy(seat => seat.Rosterindex).ThenBy(seat => seat.Playerid)
                .Select(seat =>
                {
                    var analysis = analyses.GetValueOrDefault(seat.Playerid);
                    var byGame = analysis?.Result == null ? [] : GameJson.Read<CoachingAnalysis>(analysis.Result).gameMetrics ?? [];
                    var tags = byGame.Select(game => new MatchGameTags(game.gameNumber, game.metrics
                        .Select(metric => new MatchTag(metric.technique, metric.code, metric.errors, metric.opportunities)).ToList())).ToList();
                    string state = analysis?.Result != null ? (tags.Count > 0 ? "ready" : "missing")
                        : analysis?.State == "failed" ? "failed" : analysis != null ? "pending" : "missing";
                    return new MatchDetailPlayer(seat.Playerid, seat.Player.Playername, seat.Team,
                        CanReport(player, seat), state, tags);
                }).ToList();
            var wins = MatchScoreStore.GameWins(match.Matchscores);
            var own = match.Gamematchplayers.Single(seat => seat.Playerid == player);
            return new MatchDetail(id, match.Kind, match.Mode, match.Endedat!.Value,
                match.Ratingledgers.SingleOrDefault(row => row.Playerid == player)?.Delta,
                wins.teamA, wins.teamB, own.Endreason, games, players);
        }

        public async Task<List<ReportCategoryDto>> ReportCategories() =>
            (await _unitOfWork.Matches.ReportCategoriesAsync())
                .Select(category => new ReportCategoryDto(category.Id, category.Code, category.Name, category.Description)).ToList();

        /// <summary>Record a report about another eligible participant in a completed match.</summary>
        public async Task<bool> ReportPlayerAsync(Guid reporterId, ReportPlayerRequest request)
        {
            // Kiểm tra lý do và quyền của hai participant, khóa chống gửi trùng rồi lưu report Pending;
            // phần duyệt report do luồng moderation đảm nhiệm.
            if (request.Reason == null || request.Reason.Trim().Length < 3 || request.Reason.Trim().Length > 254)
                throw new Entities.Exceptions.BadRequestException("Lý do tố cáo cần từ 3 đến 254 ký tự.");
            var ids = request.CategoryIds?.ToHashSet();
            var codes = request.CategoryCodes?.ToHashSet(StringComparer.Ordinal);
            if (ids != null && codes != null)
                throw new Entities.Exceptions.BadRequestException("Chỉ gửi một danh sách loại tố cáo.");
            int categoryCount = ids?.Count ?? codes?.Count ?? 0;
            int inputCount = request.CategoryIds?.Length ?? request.CategoryCodes?.Length ?? 0;
            if ((ids != null || codes != null) && (categoryCount == 0 || categoryCount != inputCount))
                throw new Entities.Exceptions.BadRequestException("Hãy chọn ít nhất một loại tố cáo và không chọn trùng.");

            if (PickleVerse.Multiplayer.RankedBotAccounts.Contains(request.ReportedPlayerId.ToString("N"))) return false;
            await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
            await _unitOfWork.Game.Lock($"report:{reporterId}:{request.ReportedPlayerId}:{request.MatchId}");
            var match = await _unitOfWork.Matches.GetMatchByIdAsync(request.MatchId);
            if (match == null || reporterId == request.ReportedPlayerId
                || !match.Gamematchplayers.Any(p => p.Playerid == reporterId && p.Finalizedat != null)
                || !match.Gamematchplayers.Any(p => p.Playerid == request.ReportedPlayerId && p.Finalizedat != null)) return false;
            var existing = await _unitOfWork.Matches.GetReportAsync(reporterId, request.ReportedPlayerId, request.MatchId);
            string reason = request.Reason.Trim();
            if (existing != null)
            {
                bool sameCategories = ids != null
                    ? ids.SetEquals(existing.Categories.Select(category => category.Id))
                    : codes?.SetEquals(existing.Categories.Select(category => category.Code)) ?? existing.Categories.Count == 0;
                if (existing.Reason != reason || !sameCategories)
                    throw new Entities.Exceptions.AppException("Bạn đã gửi tố cáo cho người chơi này trong trận.", System.Net.HttpStatusCode.Conflict);
                return true;
            }
            List<ReportCategory> categories = categoryCount == 0 ? []
                : await _unitOfWork.Matches.LockReportCategoriesAsync(request.CategoryIds ?? [], request.CategoryCodes ?? []);
            if (categories.Count != categoryCount)
                throw new Entities.Exceptions.BadRequestException("Loại tố cáo không còn hợp lệ. Hãy làm mới danh mục.");

            await _unitOfWork.Matches.AddReportAsync(new Reportplayerinmatch
            {
                Reporterid = reporterId, Reportedplayerid = request.ReportedPlayerId, Matchid = request.MatchId, Reason = reason,
                Categories = categories,
                Status = ReportStatus.Pending, Createdat = DateTime.UtcNow, Updatedat = DateTime.UtcNow
            });
            await _unitOfWork.SaveChangesAsync(); await tx.CommitAsync(); return true;
        }
    }
}
