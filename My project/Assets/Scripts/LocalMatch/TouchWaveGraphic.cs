// Mục đích tệp: thành phần cảm ứng Wave Graphic.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    public sealed class TouchWaveGraphic : MonoBehaviour
    {
        static readonly float[] Rotation = { 0, 90, -90, 180 };
        readonly Image[] arcs = new Image[4];
        Image echo;

        public TouchShotDirection direction { get; private set; }
        public float progress { get; private set; }
        public bool serving { get; private set; }

        internal void Initialize()
        {
            var library = UiSpriteLibrary.Current;
            for (int i = 0; i < arcs.Length; i++)
                arcs[i] = UiSpriteLibrary.CreateImage("Arc " + (i + 1), transform, library.swipeArc);
            echo = UiSpriteLibrary.CreateImage("Focused Arc Echo", transform, library.swipeArcEcho);
        }

        public void Show(TouchShotDirection selectedDirection, float selectedProgress, bool isServing)
        {
            direction = selectedDirection;
            progress = selectedProgress;
            serving = isServing;
            var library = UiSpriteLibrary.Current;
            echo.enabled = false;
            for (int i = 0; i < arcs.Length; i++)
            {
                var image = arcs[i];
                image.enabled = !serving || i != 0;
                if (!image.enabled)
                    continue;
                bool selected = (int)direction == i + 1;
                float radius = selected ? 66 + progress * 20 : i == 3 ? 74 : 57;
                image.sprite = selected ? library.swipeArcFocused : library.swipeArc;
                PlaceArc(image, radius, Rotation[i], selected ? .88f : .25f);
                if (selected)
                {
                    echo.enabled = true;
                    PlaceArc(echo, radius + 10, Rotation[i], .18f);
                }
            }
        }

        static void PlaceArc(Image image, float radius, float angle, float alpha)
        {
            image.color = new Color(1, 1, 1, alpha);
            var rect = image.rectTransform;
            rect.sizeDelta = Vector2.one * (radius / .4f);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
