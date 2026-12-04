// Mục đích tệp: thành phần Dedicated người chơi Sessions.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace PickleVerse.Multiplayer
{
    // Used on the server's main thread. Every callback is fenced by both login epoch and peer.
    public sealed class DedicatedPlayerSessions
    {
        public sealed class Connection
        {
            public readonly string Player;
            public readonly int AuthVersion;
            public readonly ulong Peer;
            /// <summary>Create the connection from the supplied player, auth version, peer.</summary>
            public Connection(string player, int authVersion, ulong peer)
            { Player = player; AuthVersion = authVersion; Peer = peer; }
        }
        readonly Dictionary<string, Connection> players = new Dictionary<string, Connection>();
        /// <summary>Find the connection.</summary>
        public Connection Find(string player) => players.TryGetValue(player, out var value) ? value : null;
        /// <summary>Return the snapshot for dedicated player sessions.</summary>
        public Connection[] Snapshot() => players.Values.ToArray();
        /// <summary>Create the heartbeat.</summary>
        public object CreateHeartbeat(string leaseId, object live) => new
        {
            LeaseId = leaseId,
            Live = live,
            // JSON GUIDs use the D form expected by the API, while roster IDs stay N.
            Sessions = players.Values.Select(p => new
            {
                PlayerId = Guid.ParseExact(p.Player, "N"),
                AuthVersion = p.AuthVersion
            }).ToArray()
        };
        /// <summary>Attempt to resolve the admit and report whether it succeeds.</summary>
        public bool TryAdmit(string player, int authVersion, ulong peer, out Connection previous)
        {
            previous = Find(player);
            if (authVersion < 0 || (previous != null && previous.AuthVersion >= authVersion)) return false;
            players[player] = new Connection(player, authVersion, peer);
            return true;
        }
        /// <summary>Remove the peer.</summary>
        public void RemovePeer(ulong peer)
        {
            var current = players.Values.FirstOrDefault(p => p.Peer == peer);
            if (current != null) players.Remove(current.Player);
        }
        /// <summary>Return the take expired for dedicated player sessions.</summary>
        public Connection TakeExpired(string player, int authVersion)
        {
            var current = Find(player);
            if (current == null || current.AuthVersion != authVersion) return null;
            players.Remove(player);
            return current;
        }
        /// <summary>Clear the dedicated player sessions state.</summary>
        public void Clear() => players.Clear();
    }
}
