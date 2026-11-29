using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface ITrainingRepository : IGenericRepository<Lesson>
    {
        /// <summary>Read all training lessons together with their linked drills.</summary>
        Task<List<Lesson>> GetAllLessonsWithDrillsAsync();
        /// <summary>Read the requested lesson and its drill links.</summary>
        Task<Lesson?> GetLessonByIdWithDrillsAsync(int lessonId);
        /// <summary>Find a training drill by its database ID.</summary>
        Task<Drill?> GetDrillByIdAsync(int drillId);
        /// <summary>Find progress for the specified player, lesson, and drill combination.</summary>
        Task<Playerlessondrill?> GetPlayerLessonDrillAsync(Guid playerId, int lessonId, int drillId);
        /// <summary>Read the player's progress for the drills under a specified lesson.</summary>
        Task<List<Playerlessondrill>> GetPlayerLessonDrillsAsync(Guid playerId, int lessonId);
        /// <summary>Read the player's recorded progress across all drills.</summary>
        Task<List<Playerlessondrill>> GetAllPlayerDrillsAsync(Guid playerId);
        /// <summary>Track new progress for a player's lesson and drill pair.</summary>
        Task AddPlayerLessonDrillAsync(Playerlessondrill pld);
        /// <summary>Update the recorded drill result and reward claim state.</summary>
        Task UpdatePlayerLessonDrillAsync(Playerlessondrill pld);
        /// <summary>Insert the lesson immediately and return its generated database ID.</summary>
        Task<int> CreateLessonAsync(Lesson lesson);
        /// <summary>Insert the drill immediately and return its generated database ID.</summary>
        Task<int> CreateDrillAsync(Drill drill);
        /// <summary>Save the relationship between the drill and lesson.</summary>
        Task LinkDrillToLessonAsync(Lessondrill ld);
    }
}
