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
    public class AiCoachingRepository : GenericRepository<Technique>, IAiCoachingRepository
    {
        /// <summary>Uses the supplied context to access techniques, mastery records, and reported errors.</summary>
        public AiCoachingRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Read the supported training techniques.</summary>
        public async Task<List<Technique>> GetAllTechniquesAsync()
        {
            return await _context.Techniques.ToListAsync();
        }

        /// <summary>Find the training technique by ID.</summary>
        public async Task<Technique?> GetTechniqueByIdAsync(int techniqueId)
        {
            return await _context.Techniques.FindAsync(techniqueId);
        }

        /// <summary>Read the player's recorded mastery for each technique.</summary>
        public async Task<List<Playertechniquemastery>> GetPlayerMasteriesAsync(Guid playerId)
        {
            return await _context.Playertechniquemasteries
                .Include(ptm => ptm.Technique)
                .Where(ptm => ptm.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Find the player's mastery record for one technique.</summary>
        public async Task<Playertechniquemastery?> GetPlayerMasteryAsync(Guid playerId, int techniqueId)
        {
            return await _context.Playertechniquemasteries
                .FirstOrDefaultAsync(ptm => ptm.Playerid == playerId && ptm.Techniqueid == techniqueId);
        }

        /// <summary>Track a new player technique mastery record.</summary>
        public async Task AddPlayerMasteryAsync(Playertechniquemastery m)
        {
            await _context.Playertechniquemasteries.AddAsync(m);
        }

        /// <summary>Update an existing player technique mastery record.</summary>
        public Task UpdatePlayerMasteryAsync(Playertechniquemastery m)
        {
            _context.Playertechniquemasteries.Update(m);
            return Task.CompletedTask;
        }

        /// <summary>Track the player's reported technique error.</summary>
        public async Task AddTechniqueErrorAsync(Playertechniqueserror err)
        {
            await _context.Playertechniqueserrors.AddAsync(err);
        }

        /// <summary>Read the latest technique errors recorded for the player.</summary>
        public async Task<List<Playertechniqueserror>> GetRecentErrorsAsync(Guid playerId, int limit = 20)
        {
            return await _context.Playertechniqueserrors
                .Include(pte => pte.Technique)
                .Where(pte => pte.Playerid == playerId)
                .OrderByDescending(pte => pte.Createdat)
                .Take(limit)
                .ToListAsync();
        }

        /// <summary>Read the technique errors used for aggregate reporting.</summary>
        public async Task<List<Playertechniqueserror>> GetAllErrorsAsync()
        {
            return await _context.Playertechniqueserrors
                .Include(pte => pte.Technique)
                .ToListAsync();
        }
    }
}
