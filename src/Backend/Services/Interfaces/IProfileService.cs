using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IProfileService
    {
        /// <summary>Read the current player's profile.</summary>
        Task<PlayerProfileResponse?> GetMyProfileAsync(Guid userId);
        /// <summary>Read a player profile by its account UUID.</summary>
        Task<PlayerProfileResponse?> GetProfileByIdAsync(Guid playerId);
        /// <summary>Apply the eligible profile changes to the target player.</summary>
        Task<bool> UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
        /// <summary>Handle legacy play-time sync requests without accepting client-reported totals.</summary>
        Task<bool> SyncTimePlayedAsync(Guid userId, long playedSeconds);
        /// <summary>Read the highest-ranked players from the leaderboard.</summary>
        Task<List<PlayerProfileResponse>> GetLeaderboardAsync(int top = 50);
    }
}
