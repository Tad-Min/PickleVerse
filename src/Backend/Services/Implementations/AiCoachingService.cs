using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.UnitOfWork;
using Entities.DTOs;
using Services.Interfaces;

namespace Services.Implementations
{
    public class AiCoachingService : IAiCoachingService
    {
        private readonly IUnitOfWork _unitOfWork;

        /// <summary>Uses stored mastery and technique errors for the legacy coaching endpoints.</summary>
        public AiCoachingService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Read the player's recorded mastery levels by technique.</summary>
        public async Task<List<MasteryDto>> GetMasteryStatusAsync(Guid playerId)
        {
            var techniques = await _unitOfWork.AiCoaching.GetAllTechniquesAsync();
            var masteries = await _unitOfWork.AiCoaching.GetPlayerMasteriesAsync(playerId);

            var result = new List<MasteryDto>();

            foreach (var t in techniques)
            {
                var m = masteries.FirstOrDefault(p => p.Techniqueid == t.Techniqueid);
                result.Add(new MasteryDto
                {
                    TechniqueId = t.Techniqueid,
                    TechniqueName = t.Techniquename,
                    MasteryScore = m?.Masteryscore ?? 0,
                    TotalAttempts = m?.Totalattempts ?? 0,
                    TotalErrors = m?.Totalerrors ?? 0
                });
            }

            return result;
        }

        /// <summary>Record a player technique error for coaching and analytics.</summary>
        public async Task<bool> LogTechniqueErrorAsync(Guid playerId, LogTechniqueErrorRequest request)
        {
            // Store the technique error.
            var errorEntity = new Playertechniqueserror
            {
                Playerid = playerId,
                Techniqueid = request.TechniqueId,
                Matchid = request.MatchId,
                Lessonid = request.LessonId,
                Errortype = request.ErrorType,
                Coachingtip = request.CoachingTip,
                Createdat = DateTime.UtcNow
            };

            await _unitOfWork.AiCoaching.AddTechniqueErrorAsync(errorEntity);

            // Update the mastery attempt and error counts.
            var mastery = await _unitOfWork.AiCoaching.GetPlayerMasteryAsync(playerId, request.TechniqueId);

            if (mastery == null)
            {
                mastery = new Playertechniquemastery
                {
                    Playerid = playerId,
                    Techniqueid = request.TechniqueId,
                    Totalattempts = 1,
                    Totalerrors = 1,
                    Lastupdatedat = DateTime.UtcNow
                };
                await _unitOfWork.AiCoaching.AddPlayerMasteryAsync(mastery);
            }
            else
            {
                mastery.Totalattempts += 1;
                mastery.Totalerrors += 1;
                mastery.Lastupdatedat = DateTime.UtcNow;
                await _unitOfWork.AiCoaching.UpdatePlayerMasteryAsync(mastery);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
