using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IAiCoachingService
    {
        /// <summary>Read the player's recorded mastery levels by technique.</summary>
        Task<List<MasteryDto>> GetMasteryStatusAsync(Guid playerId);
        /// <summary>Record a player technique error for coaching and analytics.</summary>
        Task<bool> LogTechniqueErrorAsync(Guid playerId, LogTechniqueErrorRequest request);
    }
}
