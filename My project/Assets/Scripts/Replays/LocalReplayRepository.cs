// Mục đích tệp: thành phần cục bộ phát lại kho dữ liệu.
// Nhóm chức năng: ghi, lưu và phát lại diễn biến trận đấu. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using UnityEngine;
namespace PickleVerse.Replays
{
    public interface IReplayRepository
    {
        /// <summary>Read the replay metadata.</summary>
        ReplayMetadata Read(string playerId, string matchId);
        /// <summary>Save the replay repository state.</summary>
        void Save(ReplayMetadata metadata);
        /// <summary>Write the chunk.</summary>
        void WriteChunk(ReplayMetadata metadata, ReplayChunk chunk);
        /// <summary>Read the chunk.</summary>
        ReplayChunk ReadChunk(ReplayMetadata metadata, ReplayChunkInfo chunk);
        /// <summary>Recover the and prune.</summary>
        void RecoverAndPrune(string playerId, IEnumerable<string> retained);
    }
    public sealed class LocalReplayRepository : IReplayRepository
    {
        long revision;
        public string Root { get; }
        public long Revision => Interlocked.Read(ref revision);
        /// <summary>Create the local replay repository from the supplied root.</summary>
        public LocalReplayRepository(string root)
        {
            Root = Path.GetFullPath(root);
        }
        /// <summary>Return the ID for local replay repository.</summary>
        static string Id(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 80 || value.Any(c => !(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9') && c != '-' && c != '_'))
                throw new InvalidDataException("ID replay không hợp lệ.");
            return value;
        }
        /// <summary>Compute the directory for the supplied player.</summary>
        string DirectoryFor(string player, string match) => Path.Combine(Root, Id(player), Id(match));
        /// <summary>Read the replay metadata.</summary>
        public ReplayMetadata Read(string playerId, string matchId)
        {
            string path = Path.Combine(DirectoryFor(playerId, matchId), "metadata.json");
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return null;
            // Parse the replay metadata.
            ReplayMetadata Parse(string file)
            {
                // A recorder can atomically replace the manifest while an uploader reads it.
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new StreamReader(stream);
                var m = JsonUtility.FromJson<ReplayMetadata>(reader.ReadToEnd());
                if (m != null && m.version != 1)
                    throw new NotSupportedException("Phiên bản replay chưa được hỗ trợ: " + m.version);
                if (m == null || m.playerId != playerId || m.matchId != matchId || m.actors == null || m.chunks == null)
                    throw new InvalidDataException("Metadata replay hỏng.");
                return m;
            }
            try
            {
                return Parse(path);
            }
            catch (NotSupportedException)
            {
                throw;
            }
            catch (Exception original)
            {
                if (File.Exists(path + ".bak"))
                    try
                    {
                        return Parse(path + ".bak");
                    }
                    catch { }
                throw new InvalidDataException("Không đọc được metadata replay hoặc bản dự phòng.", original);
            }
        }
        /// <summary>Save the local replay repository state.</summary>
        public void Save(ReplayMetadata m)
        {
            string dir = DirectoryFor(m.playerId, m.matchId);
            Directory.CreateDirectory(dir);
            Atomic(Path.Combine(dir, "metadata.json"), Encoding.UTF8.GetBytes(JsonUtility.ToJson(m)));
            Interlocked.Increment(ref revision);
        }
        /// <summary>Write the new replay data to a temporary file before replacing the destination.</summary>
        static void Atomic(string path, byte[] bytes)
        {
            string temp = path + ".tmp";
            using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(bytes, 0, bytes.Length);
                f.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
        /// <summary>Write the chunk.</summary>
        public void WriteChunk(ReplayMetadata m, ReplayChunk chunk)
        {
            if (chunk.frames.Count == 0)
                return;
            string name = m.chunks.Count.ToString("D6") + ".json.gz";
            using (var buffer = new MemoryStream())
            {
                using (var gzip = new GZipStream(buffer, System.IO.Compression.CompressionLevel.Fastest, true))
                using (var writer = new StreamWriter(gzip, Encoding.UTF8))
                    writer.Write(JsonUtility.ToJson(chunk));
                Atomic(Path.Combine(DirectoryFor(m.playerId, m.matchId), name), buffer.ToArray());
            }
            m.chunks.Add(new ReplayChunkInfo { file = name, start = chunk.frames[0].time, end = chunk.frames[chunk.frames.Count - 1].time });
            m.duration = chunk.frames[chunk.frames.Count - 1].time;
            Save(m);
        }
        /// <summary>Return the chunk path for local replay repository.</summary>
        string ChunkPath(ReplayMetadata m, ReplayChunkInfo chunk)
        {
            if (string.IsNullOrEmpty(chunk.file) || chunk.file != Path.GetFileName(chunk.file) || !chunk.file.EndsWith(".json.gz", StringComparison.Ordinal))
                throw new InvalidDataException("Đường dẫn replay không hợp lệ.");
            return Path.Combine(DirectoryFor(m.playerId, m.matchId), chunk.file);
        }
        /// <summary>Read the compressed chunk.</summary>
        public byte[] ReadCompressedChunk(ReplayMetadata m, ReplayChunkInfo chunk) => File.ReadAllBytes(ChunkPath(m, chunk));
        /// <summary>Read the chunk.</summary>
        public ReplayChunk ReadChunk(ReplayMetadata m, ReplayChunkInfo chunk)
        {
            using (var file = File.OpenRead(ChunkPath(m, chunk)))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzip))
            {
                var result = JsonUtility.FromJson<ReplayChunk>(reader.ReadToEnd());
                if (result?.frames == null || result.frames.Count == 0 || result.frames.Count > 120)
                    throw new InvalidDataException("Chunk replay không hợp lệ.");
                return result;
            }
        }
        /// <summary>Recover the and prune.</summary>
        public void RecoverAndPrune(string playerId, IEnumerable<string> retained)
        {
            string player = Path.Combine(Root, Id(playerId));
            if (!Directory.Exists(player))
                return;
            var keep = new HashSet<string>(retained);
            foreach (var dir in Directory.GetDirectories(player))
            {
                if (!keep.Contains(Path.GetFileName(dir)))
                {
                    Directory.Delete(dir, true);
                    continue;
                }
                try
                {
                    var m = Read(playerId, Path.GetFileName(dir));
                    if (m == null)
                        continue;
                    foreach (var file in Directory.GetFiles(dir, "*.json.gz").OrderBy(x => x, StringComparer.Ordinal))
                    {
                        if (m.chunks.Any(c => c.file == Path.GetFileName(file)))
                            continue;
                        try
                        {
                            var info = new ReplayChunkInfo { file = Path.GetFileName(file) };
                            var chunk = ReadChunk(m, info);
                            info.start = chunk.frames[0].time;
                            info.end = chunk.frames[chunk.frames.Count - 1].time;
                            m.chunks.Add(info);
                            m.duration = Math.Max(m.duration, info.end);
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning("Bỏ qua chunk replay hỏng: " + e.Message);
                        }
                    }
                    m.chunks = m.chunks.OrderBy(c => c.start).ToList();
                    Save(m);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Không phục hồi được replay: " + e.Message);
                }
            }
        }
    }
    public static class ReplayStorage
    {
        static IReplayRepository repository;
        public static IReplayRepository Repository => repository ?? (repository = new OnlineReplayRepository());
        /// <summary>Reset the replay storage state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            repository = null;
        }
    }
}
