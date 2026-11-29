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
    public class TrainingRepository : GenericRepository<Lesson>, ITrainingRepository
    {
        /// <summary>Uses the supplied context to access lessons, drills, and player training progress.</summary>
        public TrainingRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Read all training lessons together with their linked drills.</summary>
        public async Task<List<Lesson>> GetAllLessonsWithDrillsAsync()
        {
            // Return published lessons with published drill configurations so players see live content.
            return await _context.Lessons
                .Where(l => l.PublishStatus == Entities.Enums.ContentPublishStatus.Published)
                .Include(l => l.Lessondrills.Where(ld => ld.Drill.Config != null).OrderBy(ld => ld.SortOrder).ThenBy(ld => ld.Drillid))
                    .ThenInclude(ld => ld.Drill)
                .OrderBy(l => l.SortOrder).ThenBy(l => l.Lessonid)
                .ToListAsync();
        }

        /// <summary>Read the requested lesson and its drill links.</summary>
        public async Task<Lesson?> GetLessonByIdWithDrillsAsync(int lessonId)
        {
            return await _context.Lessons
                .Include(l => l.Lessondrills)
                    .ThenInclude(ld => ld.Drill)
                .FirstOrDefaultAsync(l => l.Lessonid == lessonId);
        }

        /// <summary>Find a training drill by its database ID.</summary>
        public async Task<Drill?> GetDrillByIdAsync(int drillId)
        {
            return await _context.Drills.FindAsync(drillId);
        }

        /// <summary>Find progress for the specified player, lesson, and drill combination.</summary>
        public async Task<Playerlessondrill?> GetPlayerLessonDrillAsync(Guid playerId, int lessonId, int drillId)
        {
            return await _context.Playerlessondrills
                .FirstOrDefaultAsync(pld => pld.Playerid == playerId && pld.Lessonid == lessonId && pld.Drillid == drillId);
        }

        /// <summary>Read the player's progress for the drills under a specified lesson.</summary>
        public async Task<List<Playerlessondrill>> GetPlayerLessonDrillsAsync(Guid playerId, int lessonId)
        {
            return await _context.Playerlessondrills
                .Where(pld => pld.Playerid == playerId && pld.Lessonid == lessonId)
                .ToListAsync();
        }

        /// <summary>Read the player's recorded progress across all drills.</summary>
        public async Task<List<Playerlessondrill>> GetAllPlayerDrillsAsync(Guid playerId)
        {
            return await _context.Playerlessondrills
                .Where(pld => pld.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Track new progress for a player's lesson and drill pair.</summary>
        public async Task AddPlayerLessonDrillAsync(Playerlessondrill pld)
        {
            await _context.Playerlessondrills.AddAsync(pld);
        }

        /// <summary>Update the recorded drill result and reward claim state.</summary>
        public Task UpdatePlayerLessonDrillAsync(Playerlessondrill pld)
        {
            _context.Playerlessondrills.Update(pld);
            return Task.CompletedTask;
        }

        /// <summary>Insert the lesson immediately and return its generated database ID.</summary>
        public async Task<int> CreateLessonAsync(Lesson lesson)
        {
            await _context.Lessons.AddAsync(lesson);
            await _context.SaveChangesAsync();
            return lesson.Lessonid;
        }

        /// <summary>Insert the drill immediately and return its generated database ID.</summary>
        public async Task<int> CreateDrillAsync(Drill drill)
        {
            await _context.Drills.AddAsync(drill);
            await _context.SaveChangesAsync();
            return drill.Drillid;
        }

        /// <summary>Save the relationship between the drill and lesson.</summary>
        public async Task LinkDrillToLessonAsync(Lessondrill ld)
        {
            await _context.Lessondrills.AddAsync(ld);
            await _context.SaveChangesAsync();
        }
    }
}
