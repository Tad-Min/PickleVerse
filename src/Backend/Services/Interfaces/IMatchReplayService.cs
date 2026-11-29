using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Multiplayer;
using PickleVerse.Replays;
namespace Services.Interfaces;

public interface IMatchReplayService
{
    /// <summary>Publish the replay index when the expected chunks are available and satisfy the completion rules.</summary>
    Task PublishAvailable(Guid match, int? expectedChunks = null);
    /// <summary>List available match replays for the player or administrator.</summary>
    Task<List<ReplayMetadata>> List(Guid player, bool admin = false);
    /// <summary>Read a published replay manifest after checking access to the match.</summary>
    Task<ReplayMetadata> Read(Guid player, Guid match, bool admin = false);
    /// <summary>Validate and persist replay metadata while retaining the chunks already recorded.</summary>
    Task<ReplayMetadata> Save(Guid player, Guid match, ReplayMetadata input, bool trustedServer = false);
    /// <summary>Upload a single replay chunk and return its verified metadata.</summary>
    Task<ReplayChunkInfo> Upload(Guid player, Guid match, int index, ReplayChunkUpload input, bool trustedServer = false);
    /// <summary>Store contiguous chunks from a trusted Dedicated recorder and return the batch receipt.</summary>
    Task<ReplayBatchReceipt> UploadDedicatedBatch(Guid player, Guid match, ReplayChunkBatchUpload input);
    /// <summary>Read a stored replay chunk after checking access and locating it in the manifest.</summary>
    Task<ReplayChunkUpload> Chunk(Guid player, Guid match, int index, bool admin = false);
}
