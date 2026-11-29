using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IMissionRepository : IGenericRepository<Mission>
    {
        /// <summary>Read the mission definitions that are currently available.</summary>
        Task<List<Mission>> GetAllActiveMissionsAsync();
        /// <summary>Read the player's stored mission progress.</summary>
        Task<List<Playermission>> GetPlayerMissionsAsync(Guid playerId);
        /// <summary>Find the player's progress for the requested mission.</summary>
        Task<Playermission?> GetPlayerMissionAsync(Guid playerId, int missionId);
        /// <summary>Track a new player mission progress record.</summary>
        Task AddPlayerMissionAsync(Playermission pm);
        /// <summary>Update mission progress or the player's claim state.</summary>
        Task UpdatePlayerMissionAsync(Playermission pm);
        /// <summary>Insert the mission immediately and return its generated database ID.</summary>
        Task<int> CreateMissionAsync(Mission mission);
    }
}
