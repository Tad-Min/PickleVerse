// Mục đích tệp: thành phần di chuyển đầu vào Playback.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using Fusion;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public struct MovementInputFrame : INetworkStruct
    {
        public uint sequence;
        public Vector2 axes;
        public NetworkBool running;
    }

    // Each input represents one network tick, even when movement runs at 120 Hz.
    public sealed class MovementInputPlayback
    {
        public uint Acknowledged { get; private set; }
        float remaining;
        MovementInputFrame active;
        /// <summary>Reset the movement input playback state.</summary>
        public void Reset(uint sequence) { Acknowledged = sequence; remaining = 0; }
        /// <summary>Check the take condition for the budget.</summary>
        public bool Take(float budget, float duration, Func<uint, MovementInputFrame?> read,
            out MovementInputFrame input, out float seconds)
        {
            if (remaining <= .000001f)
            {
                var next = read(Acknowledged + 1);
                if (!next.HasValue) { input = default; seconds = budget; return false; }
                active = next.Value; remaining = duration;
            }
            input = active;
            seconds = Mathf.Min(budget, remaining);
            remaining -= seconds;
            if (remaining <= .000001f) Acknowledged = active.sequence;
            return true;
        }
    }
}
