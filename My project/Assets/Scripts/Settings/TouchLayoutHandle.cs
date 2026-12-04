// Mục đích tệp: thành phần cảm ứng Layout Handle.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.Settings
{
    public sealed class TouchLayoutHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public SettingsScreen screen;
        public int index;
        /// <summary>Refresh the touch layout handle state and update object visibility.</summary>
        public void Refresh()
        {
            if (screen.Draft == null)
                return;
            if (index >= 5)
            {
                gameObject.SetActive(false);
                return;
            }
            var rect = (RectTransform)transform;
            var p = screen.Draft.touchPositions[index];
            if (screen.Draft.leftHanded)
                p.x = 1 - p.x;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.Scale(p, screen.touchBoard.rect.size);
            var size = screen.touchBoard.rect.size;
            rect.sizeDelta = Vector2.one * Mathf.Max(index == 0 ? 70 : 44, (index == 0 ? 146 : index == 4 ? 112 : 84) * Mathf.Min(size.x / 700, size.y / 390) * screen.Draft.touchScale);
            var group = GetComponent<CanvasGroup>();
            if (group)
                group.alpha = screen.Draft.touchOpacity;
        }
        /// <summary>Begin tracking the pointer drag.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            OnDrag(e);
        }
        /// <summary>Process the current pointer drag position.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(screen.touchBoard, e.position, e.pressEventCamera, out var p))
                screen.MoveTouch(index, new Vector2((p.x - screen.touchBoard.rect.xMin) / screen.touchBoard.rect.width, (p.y - screen.touchBoard.rect.yMin) / screen.touchBoard.rect.height));
        }
    }
}
