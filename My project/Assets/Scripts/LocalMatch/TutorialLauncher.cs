// Mục đích tệp: thành phần hướng dẫn Launcher.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    public sealed class TutorialLauncher : MonoBehaviour
    {
        /// <summary>Load the tutorial scene to replay the tutorial.</summary>
        public void Replay()
        {
            PickleVerse.Settings.SceneLoading.Load("Tutorial");
        }
    }
}
