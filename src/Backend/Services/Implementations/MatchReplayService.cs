using Repositories.UnitOfWork;
using System.Text.Json;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Amazon.S3;
using Microsoft.Extensions.Logging;
using PickleVerse.Replays;
using Entities.Exceptions;
using Services.Interfaces;

namespace Services.Implementations;


// One shared recording per match. Only its published S3 manifest key is indexed in SQL.
public sealed class MatchReplayService : IMatchReplayService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStorageService storage;
    private readonly ILogger<MatchReplayService> logger;

    /// <summary>Manages replay access and persists manifests and chunks in object storage.</summary>
    public MatchReplayService(IUnitOfWork unitOfWork, IStorageService storage, ILogger<MatchReplayService> logger)
    {
        _unitOfWork = unitOfWork;
        this.storage = storage;
        this.logger = logger;
    }

    /// <summary>Create a bad-request error when replay data fails validation.</summary>
    static AppException Bad(string message) => new(message, HttpStatusCode.BadRequest);
    /// <summary>Create the not-found response for an unavailable or inaccessible replay.</summary>
    static AppException Missing() => new("Không tìm thấy replay của trận đấu này.", HttpStatusCode.NotFound);
    /// <summary>Build the storage key for the match's replay manifest.</summary>
    public static string ManifestKey(Guid match) => $"replays/{match:N}/manifest.json";
    /// <summary>Build the chunk filename from its index and content hash.</summary>
    static string ChunkFile(int index, string hash) => $"{index:D6}-{hash}.json.gz";
    /// <summary>Build the object storage key for a chunk described by the replay manifest.</summary>
    static string ChunkKey(Guid match, ReplayChunkInfo chunk) => $"replays/{match:N}/{chunk.file}";
    /// <summary>Lock replay updates for the match within the current transaction.</summary>
    async Task Lock(Guid match) => await _unitOfWork.Game.Lock("replay:" + match.ToString("N"));
    /// <summary>Confirm that the caller can write replay data for the match.</summary>
    async Task<DateTime> GuardWriter(Guid player, Guid match, bool trustedServer = false)
    {
        if (!trustedServer && await _unitOfWork.Game.IsDedicated(match))
            throw new AppException("Replay trận dedicated do máy chủ ghi.", HttpStatusCode.Forbidden);
        var access=await _unitOfWork.Game.ReplayWriter(player, match) ?? throw Missing();
        if(access.Status is not (MatchStatus.Playing or MatchStatus.Finished))throw Missing();
        if (!access.writer)
            throw new AppException("Chỉ máy điều phối được ghi replay chung của trận.", HttpStatusCode.Forbidden);
        return access.started;
    }
    /// <summary>Load existing replay metadata from object storage, if present.</summary>
    async Task<ReplayMetadata?> LoadManifest(Guid match)
    {
        await using var stream = await storage.GetFileAsync(ManifestKey(match));
        if (stream == null) return null;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var header = GameJson.Read<ReplayMetadata>(await reader.ReadToEndAsync());
        if (!Guid.TryParse(header.matchId, out var id) || id != match || header.chunks == null || header.actors == null) throw Bad("Manifest replay không hợp lệ.");
        return header;
    }
    /// <summary>Write the updated replay manifest to object storage.</summary>
    async Task StoreManifest(Guid match, ReplayMetadata header)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(GameJson.Write(header)));
        await storage.PutFileAsync(stream, ManifestKey(match), "application/json");
    }
    /// <summary>Associate the stored replay manifest with its match in the database.</summary>
    Task Index(Guid match) => _unitOfWork.Game.IndexReplay(match, ManifestKey(match));

    /// <summary>Publish the replay index when the expected chunks are available and satisfy the completion rules.</summary>
    public async Task PublishAvailable(Guid match, int? expectedChunks = null)
    {
        if (expectedChunks == 0) return;
        ReplayMetadata? header;
        try { header = await LoadManifest(match); }
        catch (Exception error) when (error is IOException or HttpRequestException or AmazonS3Exception)
        {
            logger.LogWarning(error, "Replay publication deferred for {MatchId}", match);
            if (expectedChunks.HasValue) throw ReplayNotReady();
            return;
        }
        if (expectedChunks.HasValue && (header?.complete != true || header.chunks.Count != expectedChunks.Value))
            throw ReplayNotReady();
        if (header?.chunks.Count > 0) await Index(match);
    }
    /// <summary>Create the retryable conflict returned for a replay still being uploaded.</summary>
    static AppException ReplayNotReady() => new("Replay chưa được lưu đủ để công bố kết quả.", HttpStatusCode.PreconditionFailed);
    /// <summary>List available match replays for the player or administrator.</summary>
    public async Task<List<ReplayMetadata>> List(Guid player, bool admin = false)
    {
        var matches=await _unitOfWork.Game.ReplayMatches(player, admin);
        var headers = await Task.WhenAll(matches.Select(LoadManifest));
        var available = headers.OfType<ReplayMetadata>().Where(h => h.chunks.Count > 0 || !admin && !h.complete).ToList();
        foreach (var header in available.Where(h => h.chunks.Count > 0)) await Index(Guid.Parse(header.matchId));
        return available;
    }
    /// <summary>Read a published replay manifest after checking access to the match.</summary>
    public async Task<ReplayMetadata> Read(Guid player, Guid match, bool admin = false)
    {
        var canonical=ManifestKey(match);
        var key=await _unitOfWork.Game.ReplayKey(player, match, admin, canonical);
        if (key != ManifestKey(match)) throw Missing();
        var header = await LoadManifest(match) ?? throw Missing();
        if (header.chunks.Count == 0) throw Missing();
        await Index(match);
        return header;
    }
    /// <summary>Validate and persist replay metadata while retaining the chunks already recorded.</summary>
    public async Task<ReplayMetadata> Save(Guid player, Guid match, ReplayMetadata input, bool trustedServer = false)
    {
        await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
        await Lock(match);
        var started = await GuardWriter(player, match, trustedServer);
        if (input.version != 1 || input.sampleRate != 30 || !Guid.TryParse(input.playerId, out var recorder) || recorder != player
            || !Guid.TryParse(input.matchId, out var id) || id != match || input.actors == null || input.actors.Count is < 2 or > 4
            || input.actors.Any(a => a == null || !Guid.TryParse(a.id, out _) || a.bones == null || a.bones.Length > 1024 || a.bones.Any(b => b == null || b.Length > 1000)
                || a.visualId is not ("Male" or "Female") || a.team is < 0 or > 1 || a.name?.Length > 100 || a.paddlePath?.Length > 1000)) throw Bad("Metadata replay không hợp lệ.");
        var seats = await _unitOfWork.Game.ReplaySeats(match);
        if (input.actors.Select(a => Guid.Parse(a.id)).Distinct().Count() != seats.Count || input.actors.Count != seats.Count
            || input.actors.Any(a => !seats.Contains((Guid.Parse(a.id), a.team)))) throw Bad("Đội hình replay không khớp người tham gia trận.");
        var previous = await LoadManifest(match);
        if (previous != null && (previous.playerId != player.ToString("N") || GameJson.Write(previous.actors) != GameJson.Write(input.actors) || previous.night != input.night))
            throw Bad("Không được thay nguồn ghi hoặc đội hình replay đã ghi.");
        var header = previous ?? input;
        header.playerId = player.ToString("N"); header.matchId = match.ToString("N"); header.startedUtcTicks = started.Ticks;
        header.chunks = previous?.chunks ?? [];
        header.duration = header.chunks.LastOrDefault()?.end ?? 0;
        header.complete |= input.complete;
        await StoreManifest(match, header);
        if (header.chunks.Count > 0) await Index(match);
        await tx.CommitAsync();
        return header;
    }
    /// <summary>Upload a single replay chunk and return its verified metadata.</summary>
    public async Task<ReplayChunkInfo> Upload(Guid player, Guid match, int index, ReplayChunkUpload input, bool trustedServer = false)
    {
        var header = await UploadChunks(player, match, index, [input], complete: false, trustedServer);
        return header.chunks[index];
    }
    /// <summary>Store contiguous chunks from a trusted Dedicated recorder and return the batch receipt.</summary>
    public async Task<ReplayBatchReceipt> UploadDedicatedBatch(Guid player, Guid match, ReplayChunkBatchUpload input)
    {
        if (input.Chunks == null || input.Chunks.Count > ReplayChunkBatchUpload.MaxChunks || input.Chunks.Count == 0 && !input.Complete)
            throw Bad("Lô chunk replay không hợp lệ.");
        var header = await UploadChunks(player, match, input.StartIndex, input.Chunks, input.Complete, trustedServer: true);
        return new ReplayBatchReceipt(header.chunks.Count, header.complete);
    }
    /// <summary>Decode and validate a replay chunk before storing it.</summary>
    static async Task<(ReplayChunk Chunk, byte[] Data)> DecodeChunk(ReplayChunkUpload input)
    {
        if (input?.Data == null || input.Data.Length > 2800000) throw Bad("Chunk replay vượt giới hạn.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(input.Data); } catch (FormatException) { throw Bad("Chunk replay không hợp lệ."); }
        ReplayChunk chunk;
        try
        {
            await using var gzip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
            await using var decoded = new MemoryStream();
            var buffer = new byte[8192]; int size;
            while ((size = await gzip.ReadAsync(buffer)) > 0)
            { if (decoded.Length + size > 8 * 1024 * 1024) throw Bad("Chunk replay giải nén vượt giới hạn."); await decoded.WriteAsync(buffer.AsMemory(0, size)); }
            chunk = GameJson.Read<ReplayChunk>(Encoding.UTF8.GetString(decoded.ToArray()).TrimStart('\uFEFF'));
        }
        catch (InvalidDataException) { throw Bad("Chunk replay không giải nén được."); }
        catch (System.Text.Json.JsonException) { throw Bad("Nội dung chunk replay không hợp lệ."); }
        if (chunk.frames == null || chunk.frames.Count is < 1 or > 120 || chunk.events == null || chunk.events.Count > 512
            || chunk.frames.Any(f => f == null || !double.IsFinite(f.time) || f.time < 0 || f.time > 21600 || f.ball?.Length != 3 || f.ball.Any(v => !float.IsFinite(v)))) throw Bad("Snapshot replay không hợp lệ.");
        for (int i = 1; i < chunk.frames.Count; i++)
            if (chunk.frames[i].time < chunk.frames[i - 1].time) throw Bad("Thời gian replay không tăng dần.");
        return (chunk, bytes);
    }
    /// <summary>Merge validated chunks into the manifest under the match replay lock.</summary>
    async Task<ReplayMetadata> UploadChunks(Guid player, Guid match, int startIndex,
        IReadOnlyList<ReplayChunkUpload> uploads, bool complete, bool trustedServer)
    {
        if (startIndex < 0 || startIndex > 10000 - uploads.Count) throw Bad("Chunk replay vượt giới hạn.");
        var decoded = new List<(ReplayChunk Chunk, byte[] Data)>(uploads.Count);
        foreach (var upload in uploads)
            decoded.Add(await DecodeChunk(upload));

        await using var tx = await _unitOfWork.Game.BeginTransactionAsync();
        await Lock(match);
        await GuardWriter(player, match, trustedServer);
        var header = await LoadManifest(match) ?? throw Missing();
        if (startIndex > header.chunks.Count) throw Bad("Thứ tự chunk replay không hợp lệ.");
        var additions = new List<(ReplayChunkInfo Info, byte[] Data)>(uploads.Count);
        for (int i = 0; i < decoded.Count; i++)
        {
            int index = startIndex + i;
            var (chunk, bytes) = decoded[i];
            if (chunk.frames.Any(f => f.actors == null || f.actors.Length != header.actors.Count ||
                f.actors.Where((actor, j) => actor == null || actor.root?.Length != 10 ||
                    actor.bones?.Length != header.actors[j].bones.Length * 10 ||
                    actor.root.Any(value => !float.IsFinite(value)) || actor.bones.Any(value => !float.IsFinite(value))).Any()))
                throw Bad("Pose replay không hợp lệ.");
            string hash = Convert.ToHexString(SHA256.HashData(bytes));
            if (index < header.chunks.Count)
            {
                if (header.chunks[index].contentHash != hash) throw Bad("Chunk này đã được lưu với nội dung khác.");
                continue;
            }
            double start = chunk.frames[0].time;
            if (header.complete || header.chunks.LastOrDefault()?.end > start) throw Bad("Replay đã đóng hoặc thứ tự chunk không hợp lệ.");
            var info = new ReplayChunkInfo { file = ChunkFile(index, hash), contentHash = hash, start = start, end = chunk.frames[^1].time };
            header.chunks.Add(info);
            header.duration = info.end;
            additions.Add((info, bytes));
        }
        if (complete && (header.chunks.Count == 0 || header.chunks.Count != startIndex + decoded.Count))
            throw Bad("Số đoạn replay không khớp khi hoàn tất.");
        await Task.WhenAll(additions.Select(async addition =>
        {
            await using var stream = new MemoryStream(addition.Data);
            await storage.PutFileAsync(stream, ChunkKey(match, addition.Info), "application/gzip");
        }));
        if (additions.Count > 0 || complete && !header.complete)
        {
            header.complete |= complete;
            await StoreManifest(match, header);
        }
        await Index(match);
        await tx.CommitAsync();
        return header;
    }
    /// <summary>Read a stored replay chunk after checking access and locating it in the manifest.</summary>
    public async Task<ReplayChunkUpload> Chunk(Guid player, Guid match, int index, bool admin = false)
    {
        var header = await Read(player, match, admin);
        if (index < 0 || index >= header.chunks.Count) throw Missing();
        var info = header.chunks[index];
        if (info.contentHash?.Length != 64 || info.file != ChunkFile(index, info.contentHash)) throw Bad("Manifest chunk không hợp lệ.");
        await using var stream = await storage.GetFileAsync(ChunkKey(match, info)) ?? throw Missing();
        await using var bytes = new MemoryStream(); await stream.CopyToAsync(bytes);
        var data = bytes.ToArray();
        if (Convert.ToHexString(SHA256.HashData(data)) != info.contentHash) throw Bad("Dữ liệu replay không khớp hash.");
        return new ReplayChunkUpload { Data = Convert.ToBase64String(data) };
    }
}
