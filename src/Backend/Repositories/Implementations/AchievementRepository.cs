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
    public class AchievementRepository : GenericRepository<Achievement>, IAchievementRepository
    {
        /// <summary>Uses the supplied context to read and update achievements and player progress.</summary>
        public AchievementRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Read all achievement definitions.</summary>
        public async Task<List<Achievement>> GetAllAchievementsAsync()
        {
            return await _context.Achievements.ToListAsync();
        }

        /// <summary>Read the player's stored achievement progress and claim state.</summary>
        public async Task<List<Playerachievement>> GetPlayerAchievementsAsync(Guid playerId)
        {
            return await _context.Playerachievements
                .Include(pa => pa.Achievement)
                .Where(pa => pa.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Find the player's progress for a specific achievement.</summary>
        public async Task<Playerachievement?> GetPlayerAchievementAsync(Guid playerId, int achievementId)
        {
            return await _context.Playerachievements
                .Include(pa => pa.Achievement)
                .FirstOrDefaultAsync(pa => pa.Playerid == playerId && pa.Achievementid == achievementId);
        }

        /// <summary>Track a new player achievement progress record.</summary>
        public async Task AddPlayerAchievementAsync(Playerachievement pa)
        {
            await _context.Playerachievements.AddAsync(pa);
        }

        /// <summary>Update the player's achievement progress or claim status.</summary>
        public Task UpdatePlayerAchievementAsync(Playerachievement pa)
        {
            _context.Playerachievements.Update(pa);
            return Task.CompletedTask;
        }
    }
}
