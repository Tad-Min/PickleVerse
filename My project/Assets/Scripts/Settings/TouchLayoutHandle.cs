// Mục đích tệp: thành phần cảm ứng Layout Handle.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.Settings
{
    public sealed class TouchLayoutHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [System.NonSerialized] public SettingsScreen screen;
        public int index;
        // The button is drawn at this size in the prefab and scaled to the size it has in a match.
        const float Drawn = 200;
        /// <summary>Show the button where and how it will appear in a match.</summary>
        public void Refresh()
        {
            if (!screen || screen.Draft == null)
                return;
            var rect = (RectTransform)transform;
            var p = screen.Draft.touchPositions[index];
            if (screen.Draft.leftHanded)
                p.x = 1 - p.x;
            var size = screen.TouchBoard.rect.size;
            rect.anchoredPosition = Vector2.Scale(p, size);
            float wanted = Mathf.Max(index == 0 ? 70 : 44, (index == 0 ? 146 : index == 4 ? 112 : 84) * Mathf.Min(size.x / 700, size.y / 390) * screen.Draft.touchScale);
            rect.localScale = Vector3.one * (wanted / Drawn);
            GetComponent<CanvasGroup>().alpha = screen.Draft.touchOpacity;
        }
        /// <summary>Begin tracking the pointer drag.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            OnDrag(e);
        }
        /// <summary>Process the current pointer drag position.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(screen.TouchBoard, e.position, e.pressEventCamera, out var p))
                screen.MoveTouch(index, new Vector2((p.x - screen.TouchBoard.rect.xMin) / screen.TouchBoard.rect.width, (p.y - screen.TouchBoard.rect.yMin) / screen.TouchBoard.rect.height));
        }
    }
}
