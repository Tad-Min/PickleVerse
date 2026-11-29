using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse.Replays;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes replay indexes, manifests, and chunks for authorized players.</summary>
[ApiController]
[Authorize]
[Route("api/Game/replays")]
public sealed class OnlineReplaysController(IMatchReplayService replays) : ControllerBase
{
    Guid Player => User.GetPlayerId();
    /// <summary>List the replays available to the current player or administrator.</summary>
    [HttpGet]
    public Task<List<ReplayMetadata>> List() => replays.List(Player, User.IsInRole("Admin"));
    /// <summary>Return the replay manifest for the specified match after checking viewer access.</summary>
    [HttpGet("{match:guid}")]
    public Task<ReplayMetadata> Read(Guid match) => replays.Read(Player, match, User.IsInRole("Admin"));
    /// <summary>Save a match replay manifest through the authenticated recording endpoint.</summary>
    [HttpPut("{match:guid}")]
    public Task<ReplayMetadata> Save(Guid match, ReplayMetadata input) => replays.Save(Player, match, input);
    /// <summary>Upload one indexed replay chunk for the specified match.</summary>
    [HttpPut("{match:guid}/chunks/{index:int}")]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public Task<ReplayChunkInfo> Upload(Guid match, int index, ReplayChunkUpload input) => replays.Upload(Player, match, index, input);
    /// <summary>Return one indexed replay chunk after checking viewer access.</summary>
    [HttpGet("{match:guid}/chunks/{index:int}")]
    public Task<ReplayChunkUpload> Chunk(Guid match, int index) => replays.Chunk(Player, match, index, User.IsInRole("Admin"));
}
