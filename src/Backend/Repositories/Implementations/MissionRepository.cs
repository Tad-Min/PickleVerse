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
    public class MissionRepository : GenericRepository<Mission>, IMissionRepository
    {
        /// <summary>Uses the supplied context to access mission definitions and player progress.</summary>
        public MissionRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Read the mission definitions that are currently available.</summary>
        public async Task<List<Mission>> GetAllActiveMissionsAsync()
        {
            return await _context.Missions.ToListAsync();
        }

        /// <summary>Read the player's stored mission progress.</summary>
        public async Task<List<Playermission>> GetPlayerMissionsAsync(Guid playerId)
        {
            return await _context.Playermissions
                .Include(pm => pm.Mission)
                .Where(pm => pm.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Find the player's progress for the requested mission.</summary>
        public async Task<Playermission?> GetPlayerMissionAsync(Guid playerId, int missionId)
        {
            return await _context.Playermissions
                .Include(pm => pm.Mission)
                .OrderByDescending(pm => pm.Periodkey)
                .FirstOrDefaultAsync(pm => pm.Playerid == playerId && pm.Missionid == missionId);
        }

        /// <summary>Track a new player mission progress record.</summary>
        public async Task AddPlayerMissionAsync(Playermission pm)
        {
            await _context.Playermissions.AddAsync(pm);
        }

        /// <summary>Update mission progress or the player's claim state.</summary>
        public Task UpdatePlayerMissionAsync(Playermission pm)
        {
            _context.Playermissions.Update(pm);
            return Task.CompletedTask;
        }

        /// <summary>Insert the mission immediately and return its generated database ID.</summary>
        public async Task<int> CreateMissionAsync(Mission mission)
        {
            await _context.Missions.AddAsync(mission);
            await _context.SaveChangesAsync();
            return mission.Missionid;
        }
    }
}
