using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IPlayerProfileRepository : IGenericRepository<Playerprofile>
    {
        /// <summary>Find the player's profile by its account UUID.</summary>
        Task<Playerprofile?> GetByUserIdAsync(Guid userId);
        /// <summary>Read the highest-ranked players from the leaderboard.</summary>
        Task<List<Playerprofile>> GetLeaderboardAsync(int top = 50);
        /// <summary>Track a new player profile for persistence.</summary>
        Task AddProfileAsync(Playerprofile profile);
        /// <summary>Apply the eligible profile changes to the target player.</summary>
        Task UpdateProfileAsync(Playerprofile profile);
    }
}
