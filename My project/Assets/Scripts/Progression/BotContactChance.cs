// Mục đích tệp: thành phần bot Contact Chance.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;

namespace PickleVerse.Progression
{
    // One contact opportunity per incoming stroke, even across simulation ticks or swings.
    // Reset between rallies because their stroke numbers start over.
    public sealed class BotContactChance
    {
        bool decided, hit;
        int stroke;

        /// <summary>Check whether the bot contact chance has the decision.</summary>
        public bool HasDecision(int incomingStroke) => decided && stroke == incomingStroke;
        /// <summary>Check the missed condition for the incoming stroke.</summary>
        public bool Missed(int incomingStroke) => HasDecision(incomingStroke) && !hit;
        /// <summary>Resolve the random.</summary>
        public bool Resolve(Random random, int elo, int incomingStroke, bool isServe = false)
        {
            if (!HasDecision(incomingStroke) || isServe && !hit)
            {
                // Serves never intentionally whiff and do not consume return-shot randomness.
                hit = isServe || EloPolicy.BotDecision(random, elo);
                stroke = incomingStroke;
                decided = true;
            }
            return hit;
        }
        /// <summary>Reset the bot contact chance state.</summary>
        public void Reset()
        {
            decided = false;
        }
    }
}
