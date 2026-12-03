// Mục đích tệp: thành phần giao diện Safe Area.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
namespace PickleVerse.Settings
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiSafeArea : MonoBehaviour
    {
        /// <summary>Screen.safeArea minus the desktop title bar. Use this for every UI layout.</summary>
        public static Rect Area => DesktopWindow.SafeArea;
        Rect last; Vector2 size; RectTransform target;
        /// <summary>Activate the UI safe area when Unity enables the component and update the target.</summary>
        void OnEnable()
        {
            target = (RectTransform)transform;
            Apply();
        }
        /// <summary>Update the UI safe area once per rendered frame.</summary>
        void Update()
        {
            Apply();
        }
        /// <summary>Apply the UI safe area.</summary>
        void Apply()
        {
            var area = Area;
            var current = new Vector2(Screen.width, Screen.height);
            if (current.x < 1 || current.y < 1 || area == last && current == size)
                return;
            last = area;
            size = current;
            target.anchorMin = new Vector2(area.xMin / current.x, area.yMin / current.y);
            target.anchorMax = new Vector2(area.xMax / current.x, area.yMax / current.y);
            target.offsetMin = target.offsetMax = Vector2.zero;
        }
    }
}
