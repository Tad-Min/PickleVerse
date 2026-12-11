using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Entities.Enums;
using Entities.Models;
using Microsoft.Extensions.Logging;
using Repositories.UnitOfWork;
using Entities.DTOs;
using Entities.Exceptions;
using Services.Interfaces;

namespace Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AdminService> _logger;
        private readonly IContentService _content;

        /// <summary>Uses persisted account, match, and content data to implement administrative actions.</summary>
        public AdminService(IUnitOfWork unitOfWork, ILogger<AdminService> logger, IContentService content)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _content = content;
        }

        public async Task<AdminProfileResponse> GetOwnProfileAsync(Guid actor)
        {
            if (!await _unitOfWork.Game.IsAdmin(actor))
                throw new ForbiddenException("Bạn không có quyền xem hồ sơ quản trị.");

            return ToAdminProfileResponse(await _unitOfWork.Users.GetAdminProfileAsync(actor));
        }

        public async Task<AdminProfileResponse> SaveOwnProfileAsync(Guid actor, UpdateAdminProfileRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName))
                throw new BadRequestException("Vui lòng nhập họ tên.");
            if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
                throw new BadRequestException("Ngày sinh không được lớn hơn ngày hiện tại.");

            var gender = OptionalText(request.Gender)?.ToUpperInvariant();
            if (gender is not (null or "MALE" or "FEMALE" or "OTHER"))
                throw new BadRequestException("Giới tính không hợp lệ.");

            await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
            await _unitOfWork.Users.LockUserAsync(actor);
            if (!await _unitOfWork.Game.IsAdmin(actor))
                throw new ForbiddenException("Bạn không có quyền sửa hồ sơ quản trị.");

            var profile = await _unitOfWork.Users.GetAdminProfileAsync(actor);
            if (profile == null)
            {
                profile = new AdminProfile { UserId = actor };
                _unitOfWork.Users.AddAdminProfile(profile);
            }

            profile.FullName = request.FullName.Trim();
            profile.DateOfBirth = request.DateOfBirth;
            profile.Gender = gender;
            profile.Address = OptionalText(request.Address);
            profile.PhoneNumber = OptionalText(request.PhoneNumber);
            await _unitOfWork.SaveChangesAsync();
            await tx.CommitAsync();
            return ToAdminProfileResponse(profile);
        }

        static string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        static AdminProfileResponse ToAdminProfileResponse(AdminProfile? profile) => new(
            profile?.FullName ?? string.Empty, profile?.DateOfBirth, profile?.Gender, profile?.Address, profile?.PhoneNumber);

        /// <summary>Read a page of user accounts with the role and profile details needed by administrators.</summary>
        public async Task<List<AdminUserDto>> GetUsersAsync(string? search, UserStatus? status, int page = 1, int pageSize = 20)
        {
            try
            {
                var users = await _unitOfWork.Users.GetPagedUsersAsync(search, status, page, pageSize);

                return users.Select(u =>
                {
                    var player = u.Role?.Rolename == "Player" ? u.Playerprofile : null;
                    return new AdminUserDto
                    {
                        UserId = u.Userid,
                        EmailVerified = u.IsVerified,
                        Email = u.Email,
                        PlayerName = player?.Playername ?? string.Empty,
                        RoleId = u.Roleid,
                        RoleName = u.Role?.Rolename ?? "User",
                        Status = u.Status,
                        Elo = player?.Elo ?? 0,
                        TimePlayedSeconds = player?.Timeplayedseconds ?? 0,
                        CreatedAt = u.Createdat
                    };
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách người dùng cho Admin");
                throw new AppException("Không thể tải danh sách người dùng.", ex);
            }
        }

        /// <summary>Assign the requested role to the target account.</summary>
        public async Task<bool> AssignRoleAsync(Guid actor, Guid userId, int roleId)
        {
            try
            {
                await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
                if (!await _unitOfWork.Game.IsAdmin(actor)) throw new ForbiddenException("Bạn không có quyền gán vai trò.");
                await _unitOfWork.Users.LockUserAsync(userId);
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                    throw new NotFoundException("Người dùng không tồn tại.");

                var role = await _unitOfWork.Users.GetRoleByIdAsync(roleId);
                if (role == null)
                    throw new NotFoundException("Vai trò không tồn tại.");

                user.Roleid = roleId;
                user.Authversion++;
                await _unitOfWork.Users.RevokeAllRefreshTokensAsync(userId);
                _unitOfWork.Game.AddAudit(new AdminAuditRecord { AuditId = Guid.NewGuid(), ActorId = actor, TargetId = userId,
                    Action = "ROLE_ASSIGN", Details = GameJson.Write(new { roleId }), CreatedAt = DateTime.UtcNow });
                await _unitOfWork.Users.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync();
                await tx.CommitAsync();
                return true;
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gán vai trò {RoleId} cho UserId {UserId}", roleId, userId);
                throw new AppException("Gán vai trò thất bại.", ex);
            }
        }

        /// <summary>Reset the player's Elo and refresh the corresponding leaderboard data.</summary>
        public Task<bool> ResetPlayerEloAsync(Guid playerId, int defaultElo = 100) =>
            throw new AppException("Hãy dùng chức năng đặt lại tiến trình có bước xem trước tác động.", System.Net.HttpStatusCode.Gone);

        /// <summary>Mark the target account's email as verified through an administrative action.</summary>
        public async Task<bool> ManualVerifyUserEmailAsync(Guid userId)
        {
            try
            {
                await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
                await _unitOfWork.Users.LockUserAsync(userId);
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                    throw new NotFoundException("Người dùng không tồn tại.");

                user.IsVerified = true;
                await _unitOfWork.SaveChangesAsync();
                await tx.CommitAsync();
                return true;
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi kích hoạt email thủ công cho UserId {UserId}", userId);
                throw new AppException("Kích hoạt tài khoản thất bại.", ex);
            }
        }

        /// <summary>Create a mission from its configured objective, target, and reward.</summary>
        public async Task<int> CreateMissionAsync(CreateMissionRequest request)
        {
            if (request.Type is not ("DAILY" or "WEEKLY") || request.Target < 1 || request.Target > 100000
                || !Enum.IsDefined(request.Metric) || request.Reward.coins < 0 || request.Reward.gems < 0 || request.Reward.xp < 0)
                throw new AppException("Cấu hình nhiệm vụ không hợp lệ.", System.Net.HttpStatusCode.BadRequest);
            try
            {
                var scope = request.Type == "DAILY" ? PickleVerse.Progression.ProgressScope.Daily : PickleVerse.Progression.ProgressScope.Weekly;
                string code = "CMS." + Guid.NewGuid().ToString("N");
                var mission = new Mission
                {
                    Code = code,
                    Config = GameJson.Write(new PickleVerse.Progression.ProgressDefinition(code, request.MissionName, scope, request.Metric, request.Target, request.Reward)),
                    Missionname = request.MissionName,
                    Description = request.Description,
                    Type = request.Metric.ToString(),
                    Target = request.Target,
                    Reward = GameJson.Write(request.Reward)
                };
                return await _unitOfWork.Missions.CreateMissionAsync(mission);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo nhiệm vụ mới");
                throw new AppException("Tạo nhiệm vụ thất bại.", ex);
            }
        }

        /// <summary>Read recent matches with the participant and score details needed for administration.</summary>
        public async Task<List<MatchItemDto>> GetRecentMatchesAsync(int limit = 50)
        {
            try
            {
                var matches = await _unitOfWork.Matches.GetRecentMatchesAsync(limit);

                var result = new List<MatchItemDto>();
                foreach (var m in matches)
                {
                    var replay = await _unitOfWork.Matches.GetTelemetryReplayAsync(m.Matchid);
                    var score = Repositories.Game.MatchScoreStore.GameWins(m.Matchscores);
                    result.Add(new MatchItemDto
                    {
                        MatchId = m.Matchid,
                        MatchType = m.Kind,
                        TeamAScore = score.teamA,
                        TeamBScore = score.teamB,
                        CreatedAt = m.Endedat!.Value,
                        ReplayUrl = replay == null ? null : $"/api/Replays/{m.Matchid}"
                    });
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách trận đấu gần đây");
                throw new AppException("Không thể tải danh sách trận đấu.", ex);
            }
        }

        /// <summary>Read the player reports available for moderation.</summary>
        public async Task<List<AdminReportDto>> GetReportsAsync(ReportStatus? status)
        {
            try
            {
                var reports = await _unitOfWork.Matches.GetReportsAsync(status);

                var result = new List<AdminReportDto>();
                foreach (var r in reports)
                {
                    var replay = await _unitOfWork.Matches.GetTelemetryReplayAsync(r.Matchid);
                    result.Add(new AdminReportDto
                    {
                        ReporterId = r.Reporterid,
                        ReporterName = r.Reporter?.Playername ?? string.Empty,
                        ReportedPlayerId = r.Reportedplayerid,
                        ReportedPlayerName = r.Reportedplayer?.Playername ?? string.Empty,
                        MatchId = r.Matchid,
                        Reason = r.Reason,
                        Categories = r.Categories.OrderBy(category => category.SortOrder)
                            .Select(category => new ReportCategoryDto(category.Id, category.Code, category.Name, category.Description)).ToList(),
                        Status = r.Status,
                        ReviewerId = r.ReviewerId,
                        DecisionReason = r.DecisionReason,
                        CreatedAt = r.Createdat,
                        ReplayUrl = replay == null ? null : $"/api/Replays/{r.Matchid}"
                    });
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách tố cáo cho Admin");
                throw new AppException("Không thể tải danh sách tố cáo.", ex);
            }
        }

    }
}
