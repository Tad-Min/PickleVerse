using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IAiCoachingRepository : IGenericRepository<Technique>
    {
        /// <summary>Read the supported training techniques.</summary>
        Task<List<Technique>> GetAllTechniquesAsync();
        /// <summary>Find the training technique by ID.</summary>
        Task<Technique?> GetTechniqueByIdAsync(int techniqueId);
        /// <summary>Read the player's recorded mastery for each technique.</summary>
        Task<List<Playertechniquemastery>> GetPlayerMasteriesAsync(Guid playerId);
        /// <summary>Find the player's mastery record for one technique.</summary>
        Task<Playertechniquemastery?> GetPlayerMasteryAsync(Guid playerId, int techniqueId);
        /// <summary>Track a new player technique mastery record.</summary>
        Task AddPlayerMasteryAsync(Playertechniquemastery m);
        /// <summary>Update an existing player technique mastery record.</summary>
        Task UpdatePlayerMasteryAsync(Playertechniquemastery m);
        /// <summary>Track the player's reported technique error.</summary>
        Task AddTechniqueErrorAsync(Playertechniqueserror err);
        /// <summary>Read the latest technique errors recorded for the player.</summary>
        Task<List<Playertechniqueserror>> GetRecentErrorsAsync(Guid playerId, int limit = 20);
        /// <summary>Read the technique errors used for aggregate reporting.</summary>
        Task<List<Playertechniqueserror>> GetAllErrorsAsync();
    }
}
