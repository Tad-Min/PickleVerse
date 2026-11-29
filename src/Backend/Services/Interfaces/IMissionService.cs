using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IMissionService
    {
        /// <summary>Read the player's available missions, progress, and reward claim status.</summary>
        Task<List<MissionDto>> GetMyMissionsAsync(Guid playerId);
        /// <summary>Add to an unclaimed mission's progress or create the player's progress row.</summary>
        Task<bool> IncrementProgressAsync(Guid playerId, int missionId, int amount = 1);
        /// <summary>Verify that the mission target is met and grant the player's reward once.</summary>
        Task<(bool Success, string Message, int ExpGained)> ClaimRewardAsync(Guid playerId, int missionId);
    }
}
