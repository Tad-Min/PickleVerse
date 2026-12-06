// Mục đích tệp: thành phần trực tuyến phát lại kho dữ liệu.
// Nhóm chức năng: ghi, lưu và phát lại diễn biến trận đấu. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Services;
using UnityEngine;

namespace PickleVerse.Replays
{
    public interface IOnlineReplayRepository : IReplayRepository
    {
        /// <summary>Read the replay metadata.</summary>
        Task<ReplayMetadata> ReadAsync(string player, string match);
        /// <summary>Save the online replay repository state.</summary>
        Task SaveAsync(ReplayMetadata metadata);
        /// <summary>Write the chunk.</summary>
        Task WriteChunkAsync(ReplayMetadata metadata, ReplayChunk chunk);
        /// <summary>Read the chunk.</summary>
        Task<ReplayChunk> ReadChunkAsync(ReplayMetadata metadata, ReplayChunkInfo chunk);
        /// <summary>Refresh the online replay repository state.</summary>
        Task RefreshAsync();
    }
    /// <summary>Only transient metadata is cached. Recording chunks are uploaded to the authenticated API.</summary>
    public sealed class OnlineReplayRepository : IOnlineReplayRepository
    {
        readonly long? socialPost;
        /// <summary>Create the online replay repository from the supplied social post.</summary>
        public OnlineReplayRepository(long? socialPost = null) => this.socialPost = socialPost;
        readonly Dictionary<string, ReplayMetadata> headers = new Dictionary<string, ReplayMetadata>();
        (string Match, bool Ready)? latestFinalization;
        int session = -1;
        static AccountService Account
        {
            get
            {
                // A replay upload may resume after Unity has torn down the account runtime.
                var runtime = AccountRuntime.Instance;
                if (!runtime)
                    throw new OperationCanceledException("Phiên tài khoản dùng cho replay đã kết thúc.");
                return runtime.Account;
            }
        }
        /// <summary>Update the latest finalization for online replay repository.</summary>
        void Guard(string player)
        {
            var account = Account;
            if (!account.IsSignedIn || account.Profile.UserId.ToString("N") != player)
                throw new InvalidOperationException("Replay không thuộc tài khoản đang đăng nhập.");
            if (session != account.SessionVersion)
            {
                headers.Clear();
                latestFinalization = null;
                session = account.SessionVersion;
            }
        }
        /// <summary>Calculate the route from the supplied state.</summary>
        string Route(string match) => socialPost.HasValue ? $"api/Game/social/posts/{socialPost}/replay"
            : "api/Game/replays/" + Guid.Parse(match).ToString("N");
        /// <summary>Read the replay metadata.</summary>
        public ReplayMetadata Read(string player, string match)
        {
            Guard(player);
            return headers.TryGetValue(match, out var value) ? value : null;
        }
        /// <summary>Record the finalization.</summary>
        public void RecordFinalization(string player, string match, bool ready)
        {
            Guard(player);
            latestFinalization = (match, ready);
        }
        /// <summary>Return the finalized availability for online replay repository.</summary>
        public bool? FinalizedAvailability(string player, string match)
        {
            Guard(player);
            return latestFinalization?.Match == match ? latestFinalization.Value.Ready : (bool?)null;
        }
        /// <summary>Refresh the online replay repository state.</summary>
        public Task RefreshAsync() => RefreshAsync(default);
        /// <summary>Refresh the online replay repository state.</summary>
        public async Task RefreshAsync(CancellationToken cancellation)
        {
            Guard(Account.Profile?.UserId.ToString("N"));
            int requestedSession = session;
            var list = await Account.SendAuthorizedAsync<List<ReplayMetadata>>("GET", "api/Game/replays", cancellation: cancellation);
            cancellation.ThrowIfCancellationRequested();
            if (requestedSession != Account.SessionVersion) return;
            headers.Clear();
            foreach (var metadata in list)
                headers[metadata.matchId] = metadata;
        }
        /// <summary>Read the replay metadata.</summary>
        public Task<ReplayMetadata> ReadAsync(string player, string match) => ReadAsync(player, match, default);
        /// <summary>Read the replay metadata.</summary>
        public async Task<ReplayMetadata> ReadAsync(string player, string match, CancellationToken cancellation)
        {
            Guard(player);
            int requestedSession = session;
            var metadata = await Account.SendAuthorizedAsync<ReplayMetadata>("GET", Route(match), cancellation: cancellation);
            cancellation.ThrowIfCancellationRequested();
            if (requestedSession == Account.SessionVersion) headers[match] = metadata;
            return metadata;
        }
        /// <summary>Save the online replay repository state.</summary>
        public async Task SaveAsync(ReplayMetadata metadata)
        {
            Guard(metadata.playerId);
            var saved = await Retry(() => Account.SendAuthorizedAsync<ReplayMetadata>("PUT", Route(metadata.matchId), metadata));
            headers[metadata.matchId] = saved;
            metadata.chunks = saved.chunks;
            metadata.duration = saved.duration;
            metadata.startedUtcTicks = saved.startedUtcTicks;
            metadata.complete = saved.complete;
        }
        sealed class ChunkData { public string data; }
        /// <summary>Write the chunk.</summary>
        public async Task WriteChunkAsync(ReplayMetadata metadata, ReplayChunk chunk)
        {
            if (chunk.frames.Count == 0)
                return;
            Guard(metadata.playerId);
            int index = metadata.chunks.Count;
            string json = JsonUtility.ToJson(chunk);
            string payload = await Task.Run(() =>
            {
                using (var bytes = new MemoryStream())
                {
                    using (var gzip = new GZipStream(bytes, System.IO.Compression.CompressionLevel.Fastest, true))
                    {
                        var raw = Encoding.UTF8.GetBytes(json);
                        gzip.Write(raw, 0, raw.Length);
                    }
                    return Convert.ToBase64String(bytes.ToArray());
                }
            });
            var info = await Retry(() => Account.SendAuthorizedAsync<ReplayChunkInfo>("PUT", Route(metadata.matchId) + "/chunks/" + index, new ChunkData { data = payload }));
            metadata.chunks.Add(info);
            metadata.duration = info.end;
            headers[metadata.matchId] = metadata;
        }
        /// <summary>Read the chunk.</summary>
        public async Task<ReplayChunk> ReadChunkAsync(ReplayMetadata metadata, ReplayChunkInfo info)
        {
            Guard(Account.Profile?.UserId.ToString("N"));
            int index = metadata.chunks.FindIndex(c => c.file == info.file);
            if (index < 0)
                throw new InvalidDataException("Không tìm thấy chunk replay.");
            var payload = await Account.SendAuthorizedAsync<ChunkData>("GET", Route(metadata.matchId) + "/chunks/" + index);
            string json = await Task.Run(() =>
            {
                using (var gzip = new GZipStream(new MemoryStream(Convert.FromBase64String(payload.data)), CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip))
                    return reader.ReadToEnd();
            });
            var chunk = JsonUtility.FromJson<ReplayChunk>(json);
            if (chunk?.frames == null || chunk.frames.Count == 0 || chunk.frames.Count > 120)
                throw new InvalidDataException("Snapshot replay không hợp lệ.");
            return chunk;
        }
        /// <summary>Retry the command.</summary>
        static async Task<T> Retry<T>(Func<Task<T>> command)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return await command();
                }
                catch (Services.Api.ApiException error) when (attempt < 2 && (error.StatusCode >= 500 || error.StatusCode <= 0))
                {
                    await Task.Delay((attempt + 1) * 500);
                }
            }
        }
        // Synchronous file adapters remain available for isolated format tests only.
        /// <summary>Save the online replay repository state.</summary>
        public void Save(ReplayMetadata metadata) => throw new InvalidOperationException("Await SaveAsync for online replays.");
        /// <summary>Write the chunk.</summary>
        public void WriteChunk(ReplayMetadata metadata, ReplayChunk chunk) => throw new InvalidOperationException("Await WriteChunkAsync for online replays.");
        /// <summary>Read the chunk.</summary>
        public ReplayChunk ReadChunk(ReplayMetadata metadata, ReplayChunkInfo info) => throw new InvalidOperationException("Await ReadChunkAsync for online replays.");
        /// <summary>Recover the and prune.</summary>
        public void RecoverAndPrune(string player, IEnumerable<string> retained)
        {
            Guard(player);
        }
    }
}
