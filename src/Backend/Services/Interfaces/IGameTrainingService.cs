using Entities.Game;
using PickleVerse.Progression;

namespace Services.Interfaces;

public interface IGameTrainingService
{
    /// <summary>Convert current training content and progress into the legacy lesson response.</summary>
    Task<List<LessonDto>> LegacyLessons(Guid id);
    /// <summary>Start or resume an eligible training attempt from the current drill catalog.</summary>
    Task<GameSnapshot> StartTraining(Guid id, StartTrainingRequest request);
    /// <summary>Validate and save a training checkpoint or finalize the attempt when requested.</summary>
    Task<GameSnapshot> UpdateTraining(Guid id, TrainingUpdateRequest request, bool complete);
    /// <summary>Synchronize a locally recorded practice attempt and handle retries with the same attempt ID.</summary>
    Task<TrainingSyncResult> SyncTraining(Guid id, TrainingSyncRequest request);
}
