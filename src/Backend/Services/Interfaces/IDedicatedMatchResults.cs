using Entities.Game;

namespace Services.Interfaces;

public interface IDedicatedMatchResults
{
    /// <summary>Validate the roster and score reports from the assigned worker and finalize the Dedicated match.</summary>
    Task CompleteDedicated(Guid match, List<DedicatedPlayerResult> input, int? replayChunkCount = null);
    /// <summary>End an active Dedicated match when its assigned worker can no longer finish it.</summary>
    Task InterruptDedicated(Guid match);
}
