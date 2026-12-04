// Mục đích tệp: thành phần tiến trình Models.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;

namespace PickleVerse.Progression
{
    public static class CurrencyPolicy
    {
        /// <summary>Check the migrate condition for the player.</summary>
        public static bool Migrate(PlayerProfile player)
        {
            if (player.currencyVersion >= 1)
                return false;
            // Version 0 had only gameplay gems. No payment or verified top-up existed.
            player.gems = 0;
            player.currencyVersion = 1;
            return true;
        }
    }
    // Captures gameplay facts, once per stroke, only after the rules accept its landing/return.
    public sealed class StrokeProgressTracker
    {
        int hitter = -1, stroke, acceptedStroke = -1;
        bool serve;
        readonly Dictionary<int, int> returns = new Dictionary<int, int>(), serves = new Dictionary<int, int>();
        /// <summary>Launch the player.</summary>
        public void Launch(int player, bool isServe, int sequence)
        {
            hitter = player;
            serve = isServe;
            stroke = sequence;
        }
        /// <summary>Accept the flight.</summary>
        public void AcceptFlight()
        {
            if (hitter < 0 || acceptedStroke == stroke)
                return;
            acceptedStroke = stroke;
            var counts = serve ? serves : returns;
            counts[hitter] = counts.TryGetValue(hitter, out var value) ? value + 1 : 1;
        }
        /// <summary>Process new rally and update the hitter.</summary>
        public void NewRally()
        {
            hitter = -1;
            acceptedStroke = -1;
        }
        /// <summary>Return the returns for stroke progress tracker.</summary>
        public int Returns(int player) => returns.TryGetValue(player, out var count) ? count : 0;
        /// <summary>Return the serves for stroke progress tracker.</summary>
        public int Serves(int player) => serves.TryGetValue(player, out var count) ? count : 0;
    }

}
