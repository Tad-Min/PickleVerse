using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IAdminService
    {
        Task<AdminProfileResponse> GetOwnProfileAsync(Guid actor);
        Task<AdminProfileResponse> SaveOwnProfileAsync(Guid actor, UpdateAdminProfileRequest request);

        // W01 - User Management & RBAC
        /// <summary>Read a page of user accounts with the role and profile details needed by administrators.</summary>
        Task<List<AdminUserDto>> GetUsersAsync(string? search, UserStatus? status, int page = 1, int pageSize = 20);
        /// <summary>Assign the requested role to the target account.</summary>
        Task<bool> AssignRoleAsync(Guid actor, Guid userId, int roleId);
        /// <summary>Reset the player's Elo and refresh the corresponding leaderboard data.</summary>
        Task<bool> ResetPlayerEloAsync(Guid playerId, int defaultElo = 100);
        /// <summary>Mark the target account's email as verified through an administrative action.</summary>
        Task<bool> ManualVerifyUserEmailAsync(Guid userId);

        // W02 - Content CMS
        /// <summary>Create a mission from its configured objective, target, and reward.</summary>
        Task<int> CreateMissionAsync(CreateMissionRequest request);

        // W03 - Match Monitoring
        /// <summary>Read recent matches with the participant and score details needed for administration.</summary>
        Task<List<MatchItemDto>> GetRecentMatchesAsync(int limit = 50);

        // W04 - Moderation & Tribunal
        /// <summary>Read the player reports available for moderation.</summary>
        Task<List<AdminReportDto>> GetReportsAsync(ReportStatus? status);

        // W05 - Analytics & Telemetry
    }
}
