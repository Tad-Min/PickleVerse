using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IAchievementService
    {
        /// <summary>Read the player's achievement progress and reward claim status.</summary>
        Task<List<AchievementDto>> GetMyAchievementsAsync(Guid playerId);
        /// <summary>Add to an unclaimed achievement's progress or create the player's progress row.</summary>
        Task<bool> IncrementProgressAsync(Guid playerId, int achievementId, int amount = 1);
        /// <summary>Validate the achievement claim and grant its reward when eligible.</summary>
        Task<(bool Success, string Message, int ExpGained)> ClaimRewardAsync(Guid playerId, int achievementId);
    }
}
