using System.Security.Claims;
using Entities.Game;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse.Progression;
using PickleVerse.Replays;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Issues admission tickets for authenticated game clients.</summary>
[ApiController]
[Route("api/Game/dedicated")]
public sealed class DedicatedController(IDedicatedServerService server) : ControllerBase
{
    /// <summary>Request a match admission ticket tied to the authenticated player and session version.</summary>
    [Authorize, HttpPost("ticket")]
    public Task<DedicatedTicket> Ticket(DedicatedCommand request) => server.Ticket(
        User.GetPlayerId(), request,
        int.Parse(User.FindFirstValue("auth_version")!, System.Globalization.CultureInfo.InvariantCulture));
}

/// <summary>Exposes match allocation, heartbeat, results, and telemetry operations to Dedicated workers.</summary>
[ApiController]
[Route("api/Server")]
public sealed class DedicatedWorkerController(IDedicatedServerService server) : ControllerBase
{
    /// <summary>Verify the worker credential and return its normalized identifier.</summary>
    string Authenticate()
    {
        if (!server.Authenticate(Request.Headers["X-Game-Server-Key"].ToString()))
            throw new Entities.Exceptions.AppException("Không có quyền truy cập máy chủ.", System.Net.HttpStatusCode.Unauthorized);
        if (!Guid.TryParseExact(Request.Headers["X-Game-Worker"].ToString(), "N", out var worker))
            throw new Entities.Exceptions.AppException("Mã worker không hợp lệ.", System.Net.HttpStatusCode.BadRequest);
        return worker.ToString("N");
    }
    /// <summary>Return the next allocation available to the authenticated worker and its protocol version.</summary>
    [HttpPost("poll")] public Task<DedicatedAllocation?> Poll([FromHeader(Name = "X-Game-Protocol")] int protocol) => server.Poll(Authenticate(), protocol);
    /// <summary>Mark the worker allocation ready, renew its lease, and return current instructions.</summary>
    [HttpPost("ready")] public Task<DedicatedHeartbeat> Ready(DedicatedCommand request) => server.Renew(request, true, Authenticate());
    /// <summary>Renew an authenticated worker's lease and return current instructions.</summary>
    [HttpPost("heartbeat")] public Task<DedicatedHeartbeat> Heartbeat(DedicatedCommand request) => server.Renew(request, false, Authenticate());
    /// <summary>Acknowledge a pending operation on behalf of the authenticated worker.</summary>
    [HttpPost("operations/ack")] public Task Acknowledge(DedicatedCommand request) => server.Acknowledge(request, Authenticate());
    /// <summary>Check whether the worker may admit the player specified in the request.</summary>
    [HttpPost("admission")] public Task AuthorizeAdmission(DedicatedAdmissionCommand request) => server.AuthorizeAdmission(request, Authenticate());
    /// <summary>Submit the completed match report on behalf of its authenticated worker.</summary>
    [HttpPost("complete")] public Task Complete(DedicatedCompletion request) => server.Complete(request, Authenticate());
    /// <summary>Release the allocation held by the authenticated worker.</summary>
    [HttpPost("release")] public Task Release(DedicatedCommand request) => server.Release(request, Authenticate());
    /// <summary>Accept a shot telemetry batch for the worker's match lease.</summary>
    [HttpPost("{lease}/telemetry")] public Task<TelemetryReceipt> Telemetry(string lease, TelemetryBatch batch) => server.Telemetry(lease, batch, Authenticate());
    /// <summary>Save the replay manifest for a match held by the authenticated worker.</summary>
    [HttpPost("{lease}/replay")] public Task<ReplayMetadata> Replay(string lease, ReplayMetadata metadata) => server.SaveReplay(lease, metadata, Authenticate());
    /// <summary>Save one indexed replay chunk for the worker's match lease.</summary>
    [HttpPost("{lease}/replay/chunks/{index:int}")] public Task<ReplayChunkInfo> Chunk(string lease, int index, ReplayChunkUpload chunk) => server.UploadReplay(lease, index, chunk, Authenticate());
    /// <summary>Save a batch of replay chunks for the worker's match lease.</summary>
    [HttpPost("{lease}/replay/chunks/batch"), RequestSizeLimit(12 * 1024 * 1024)]
    public Task<ReplayBatchReceipt> ReplayBatch(string lease, ReplayChunkBatchUpload batch) => server.UploadReplayBatch(lease, batch, Authenticate());
}
