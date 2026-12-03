// Mục đích tệp: thành phần cú đánh Request lịch sử.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;

namespace PickleVerse.Multiplayer
{
    // Request IDs survive a delayed echo and are unique across device takeovers.
    public sealed class ShotRequestHistory
    {
        const int Capacity = 64;
        readonly HashSet<string> seen = new HashSet<string>();
        readonly Queue<string> order = new Queue<string>();
        public string Current { get; private set; }
        /// <summary>Check the contains condition for the shot request history.</summary>
        public bool Contains(string id) => id != null && seen.Contains(id);
        /// <summary>Add the shot request history and unregister the stored entry.</summary>
        public bool Add(string id)
        {
            if (!Guid.TryParseExact(id, "N", out _) || !seen.Add(id)) return false;
            order.Enqueue(id);
            if (order.Count > Capacity) seen.Remove(order.Dequeue());
            Current = id;
            return true;
        }
        /// <summary>Reject the current.</summary>
        public bool RejectCurrent(string id)
        {
            if (id == null || Current != id) return false;
            Current = null;
            return true;
        }
        /// <summary>Clear the shot request history state.</summary>
        public void Clear() { seen.Clear(); order.Clear(); Current = null; }
    }
}
