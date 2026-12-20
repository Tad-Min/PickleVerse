// Mục đích tệp: thu nhỏ một bảng có kích thước cố định để vừa khung chứa.
// Nhóm chức năng: bố cục giao diện trên nhiều tỉ lệ màn hình.
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Keeps a panel at its designed size and scales it down only when the screen is too small for it.
    /// "needed" is the room the panel takes together with the tabs that stick out of it.
    /// </summary>
    public sealed class UiFit : MonoBehaviour
    {
        public Vector2 needed = new Vector2(1280, 720);
        RectTransform area;
        Vector2 size;

        void OnEnable()
        {
            area = transform.parent as RectTransform;
            size = Vector2.zero;
            LateUpdate();
        }
        void LateUpdate()
        {
            if (!area || area.rect.size == size)
                return;
            size = area.rect.size;
            transform.localScale = Vector3.one * Scale(size, needed);
        }
        public static float Scale(Vector2 room, Vector2 needed) =>
            Mathf.Clamp(Mathf.Min(room.x / Mathf.Max(1, needed.x), room.y / Mathf.Max(1, needed.y)), .1f, 1);
    }
}
