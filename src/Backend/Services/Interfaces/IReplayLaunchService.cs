using Entities.DTOs;
using Entities.Game;
using PickleVerse.Replays;

namespace Services.Interfaces;

public interface IReplayLaunchService
{
    /// <summary>Issue an expiring one-time launch code for the authorized administrator and match.</summary>
    Task<ReplayLaunchLink> Issue(Guid admin, int authVersion, Guid match);
    /// <summary>Consume a launch code and issue a short-lived viewing token for the match.</summary>
    Task<ReplayLaunchView> Redeem(string code);
    /// <summary>Read the replay manifest using a valid viewing token.</summary>
    Task<ReplayMetadata> Read(string token, Guid match);
    /// <summary>Read one replay chunk using a valid viewing token.</summary>
    Task<ReplayChunkUpload> Chunk(string token, Guid match, int index);
}
