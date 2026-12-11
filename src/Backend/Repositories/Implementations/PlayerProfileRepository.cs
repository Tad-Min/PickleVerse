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
    public class PlayerProfileRepository : GenericRepository<Playerprofile>, IPlayerProfileRepository
    {
        /// <summary>Uses the supplied context to access player profiles and leaderboard data.</summary>
        public PlayerProfileRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Find the player's profile by its account UUID.</summary>
        public async Task<Playerprofile?> GetByUserIdAsync(Guid userId)
        {
            return await _context.Playerprofiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Userid == userId && p.User.Role.Rolename == "Player");
        }

        /// <summary>Read the highest-ranked players from the leaderboard.</summary>
        public async Task<List<Playerprofile>> GetLeaderboardAsync(int top = 50)
        {
            return await _context.Playerprofiles
                .Include(p => p.User)
                .Where(p => p.User.Role.Rolename == "Player")
                .OrderByDescending(p => p.Elo)
                .ThenByDescending(p => p.Wincount)
                .Take(top)
                .ToListAsync();
        }

        /// <summary>Track a new player profile for persistence.</summary>
        public async Task AddProfileAsync(Playerprofile profile)
        {
            await _context.Playerprofiles.AddAsync(profile);
        }

        /// <summary>Apply the eligible profile changes to the target player.</summary>
        public Task UpdateProfileAsync(Playerprofile profile)
        {
            if (_context.Entry(profile).State == EntityState.Detached)
                _context.Playerprofiles.Update(profile);
            return Task.CompletedTask;
        }
    }
}
