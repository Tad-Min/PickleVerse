using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Replays;

namespace Services.Interfaces;

public interface IDedicatedServerService
{
    /// <summary>Validate the configured service credential for access to the Dedicated worker API.</summary>
    bool Authenticate(string key);
    /// <summary>Issue a Dedicated connection ticket for the authenticated player in the allocated match.</summary>
    Task<DedicatedTicket> Ticket(Guid player, DedicatedCommand request, int authVersion);
    /// <summary>Offer an available match allocation to a compatible Dedicated worker.</summary>
    Task<DedicatedAllocation?> Poll(string workerId, int protocol);
    /// <summary>Refresh a worker lease and return the current match state and any pending operation.</summary>
    Task<DedicatedHeartbeat> Renew(DedicatedCommand request, bool ready, string worker);
    /// <summary>Acknowledge an outstanding operation using the matching lease and operation identifier.</summary>
    Task Acknowledge(DedicatedCommand request, string worker);
    /// <summary>Confirm that the player's session and membership allow admission to the Dedicated match.</summary>
    Task AuthorizeAdmission(DedicatedAdmissionCommand request, string worker);
    /// <summary>List Dedicated matches with their current allocation and operation state.</summary>
    Task<List<Entities.DTOs.LiveMatchDto>> LiveMatches();
    /// <summary>Validate lease ownership and commit the Dedicated match results.</summary>
    Task Complete(DedicatedCompletion request, string worker);
    /// <summary>Release the allocation owned by the worker and reconcile the match when necessary.</summary>
    Task Release(DedicatedCommand request, string worker);
    /// <summary>Find and interrupt Dedicated matches with expired allocations or startup reservations.</summary>
    Task InterruptExpired();
    /// <summary>Validate the worker lease and pass match telemetry to the coaching service.</summary>
    Task<TelemetryReceipt> Telemetry(string lease, TelemetryBatch batch, string worker);
    /// <summary>Save the metadata for a replay recorded by the Dedicated worker.</summary>
    Task<ReplayMetadata> SaveReplay(string lease, ReplayMetadata metadata, string worker);
    /// <summary>Upload and verify a replay chunk submitted by the Dedicated worker.</summary>
    Task<ReplayChunkInfo> UploadReplay(string lease, int index, ReplayChunkUpload chunk, string worker);
    /// <summary>Upload a batch of replay chunks and record the completion flag when supplied.</summary>
    Task<ReplayBatchReceipt> UploadReplayBatch(string lease, ReplayChunkBatchUpload batch, string worker);
}
