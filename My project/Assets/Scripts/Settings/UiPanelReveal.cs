// Mục đích tệp: thành phần giao diện Panel Reveal.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
namespace PickleVerse.Settings
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPanelReveal : MonoBehaviour
    {
        CanvasGroup group; float elapsed;
        /// <summary>Activate the UI panel reveal when Unity enables the component and resolve its Unity component references.</summary>
        void OnEnable()
        {
            group = GetComponent<CanvasGroup>();
            elapsed = 0;
            group.alpha = 0;
        }
        /// <summary>Update the UI panel reveal once per rendered frame and update the elapsed.</summary>
        void Update()
        {
            if (elapsed >= .24f)
                return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / .24f);
            group.alpha = 1 - Mathf.Pow(1 - t, 3);
        }
        /// <summary>Deactivate the UI panel reveal when Unity disables the component and update the alpha.</summary>
        void OnDisable()
        {
            if (group)
                group.alpha = 1;
        }
    }
}
