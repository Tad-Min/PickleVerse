// Mục đích tệp: thành phần nhiều người chơi scene cấu hình.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine.SceneManagement;

namespace PickleVerse.Multiplayer.Services
{
    public static class MultiplayerSceneConfiguration
    {
        public const ushort ProtocolVersion = 22;
        public const string Release = "20261121-p22";
        public const string RoomPath = "Assets/Scenes/UI/PlayMultiplayer.unity";
        public const string CourtPath = "Assets/Scenes/MultiplayerCourt.unity";
        public const string LobbyPath = "Assets/Scenes/PhotonLobby.unity";
        /// <summary>Validate the multiplayer scene configuration.</summary>
        public static void Validate()
        {
            foreach (var path in new[] { RoomPath, CourtPath, LobbyPath })
                if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                    throw new InvalidOperationException("Scene chưa được bật trong Build Profile: " + path + ". " + ConfigurationHelp);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !string.IsNullOrEmpty(scene.path) && SceneUtility.GetBuildIndexByScenePath(scene.path) < 0)
                    throw new InvalidOperationException("Scene đang mở chưa có trong Build Profile: " + scene.path + ". Đóng scene phụ hoặc thêm vào build trước khi kết nối.");
            }
        }

        static string ConfigurationHelp =>
#if UNITY_EDITOR
            "Dừng Play, chọn PickleVerse > Multiplayer > Configure scenes for testing rồi chạy lại.";
#else
            "Build lại với profile MultiplayerWindows và dùng cùng bản build multiplayer mới trên mọi máy.";
#endif
    }
}
