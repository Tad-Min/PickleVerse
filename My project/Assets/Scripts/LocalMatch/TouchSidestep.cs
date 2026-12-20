// Mục đích tệp: dời một mảnh HUD khi nút đánh cảm ứng nằm bên trái (đảo tay thuận).
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>A piece on the left edge that steps aside while the touch shot buttons are there.</summary>
    public sealed class TouchSidestep : MonoBehaviour
    {
        public Vector2 shift;
        bool aside;

        public void Step(bool away)
        {
            if (aside == away)
                return;
            aside = away;
            ((RectTransform)transform).anchoredPosition += away ? shift : -shift;
        }
    }
}
