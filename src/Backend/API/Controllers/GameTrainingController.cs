using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes training attempts, checkpoints, completion, and offline synchronization.</summary>
[ApiController]
[Authorize]
[Route("api/Game")]
public sealed class GameTrainingController(IGameTrainingService training) : ControllerBase
{
    Guid Player => User.GetPlayerId();

    /// <summary>Synchronize a locally recorded practice attempt and handle retries with the same attempt ID.</summary>
    [HttpPost("training/sync")]
    public Task<TrainingSyncResult> SyncTraining(TrainingSyncRequest request) => training.SyncTraining(Player, request);
    /// <summary>Start the requested authenticated training attempt.</summary>
    [HttpPost("training/start")]
    public Task<GameSnapshot> Start(StartTrainingRequest request) => training.StartTraining(Player, request);
    /// <summary>Save partial progress for the player's current training attempt.</summary>
    [HttpPost("training/checkpoint")]
    public Task<GameSnapshot> Checkpoint(TrainingUpdateRequest request) => training.UpdateTraining(Player, request, false);
    /// <summary>Finalize the player's training attempt using the submitted result.</summary>
    [HttpPost("training/complete")]
    public Task<GameSnapshot> Complete(TrainingUpdateRequest request) => training.UpdateTraining(Player, request, true);
}
