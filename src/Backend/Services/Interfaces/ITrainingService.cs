using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface ITrainingService
    {
        /// <summary>Read the training lessons and their associated drills.</summary>
        Task<List<LessonDto>> GetLessonsAsync(Guid playerId);
        /// <summary>Record a drill result and update the player's training progress.</summary>
        Task<SubmitDrillResponse> SubmitDrillResultAsync(Guid playerId, SubmitDrillRequest request);
    }
}
