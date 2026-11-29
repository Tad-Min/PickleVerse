using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IAchievementRepository : IGenericRepository<Achievement>
    {
        /// <summary>Read all achievement definitions.</summary>
        Task<List<Achievement>> GetAllAchievementsAsync();
        /// <summary>Read the player's stored achievement progress and claim state.</summary>
        Task<List<Playerachievement>> GetPlayerAchievementsAsync(Guid playerId);
        /// <summary>Find the player's progress for a specific achievement.</summary>
        Task<Playerachievement?> GetPlayerAchievementAsync(Guid playerId, int achievementId);
        /// <summary>Track a new player achievement progress record.</summary>
        Task AddPlayerAchievementAsync(Playerachievement pa);
        /// <summary>Update the player's achievement progress or claim status.</summary>
        Task UpdatePlayerAchievementAsync(Playerachievement pa);
    }
}
