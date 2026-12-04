// Mục đích tệp: thành phần cài đặt Launcher.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
namespace PickleVerse.Settings
{
    public sealed class SettingsLauncher : MonoBehaviour
    {
        /// <summary>Open the settings.</summary>
        public void OpenSettings()
        {
            SettingsOverlay.Open();
        }
    }
}
