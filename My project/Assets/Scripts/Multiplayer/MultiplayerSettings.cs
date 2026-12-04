// Mục đích tệp: thành phần nhiều người chơi cài đặt.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
namespace PickleVerse.Multiplayer
{
    [CreateAssetMenu(menuName = "PickleVerse/Multiplayer Settings")]
    public sealed class MultiplayerSettings : ScriptableObject
    {
        public string photonRegion = "asia";
        public string environment = "pickleverse-test";
        public string singlesQueue = "PickleVerse-1v1", doublesQueue = "PickleVerse-2v2";
        public float reconnectSeconds = 30;
        public GameObject playerPrefab, matchPrefab;
        public GameObject dedicatedPlayerPrefab, dedicatedMatchPrefab;
        /// <summary>Return the player prefab for multiplayer settings.</summary>
        public GameObject PlayerPrefab(bool dedicated) => dedicated ? dedicatedPlayerPrefab : playerPrefab;
        /// <summary>Return the match prefab for multiplayer settings.</summary>
        public GameObject MatchPrefab(bool dedicated) => dedicated ? dedicatedMatchPrefab : matchPrefab;
        public GameObject maleActorPrefab, femaleActorPrefab, ballVisualPrefab;
        public GameObject landingMarkerPrefab, aimMarkerPrefab;
        public float contactAssistRadius = .45f;
        public float cameraHeight = 5.3f, cameraDistance = 4.21f, cameraPitch = 31f, cameraFieldOfView = 60f;
        public Material ballMaterial, trailMaterial, teamAMaterial, teamBMaterial;
    }
}
