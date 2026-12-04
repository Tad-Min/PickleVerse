// Mục đích tệp: thành phần sân camera.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using PickleVerse.LocalMatch;
namespace PickleVerse.Multiplayer
{
    public sealed class CourtCamera : MonoBehaviour
    {
        public Transform target;
        int previousEnd;
        /// <summary>Process snap to player and resolve its Unity component references.</summary>
        public void SnapToPlayer()
        {
            if (!target || !MultiplayerApp.Instance)
                return;
            var player = target.GetComponent<NetworkPlayer>();
            if (player && !player.IsSpawned)
                return;
            int end = target.GetComponent<NetworkPlayer>()?.CourtEnd ?? (target.forward.z > 0 ? -1 : 1);
            CourtFollowView.Apply(GetComponent<Camera>(), player ? player.PresentedPosition : target.position, end, Doubles, 0, true);
            previousEnd = end;
        }
        /// <summary>Update the court camera after the frame's regular updates and resolve its Unity component references.</summary>
        void LateUpdate()
        {
            if (target == null || !MultiplayerApp.Instance)
                return;
            var player = target.GetComponent<NetworkPlayer>();
            if (player && !player.IsSpawned)
                return;
            int end = target.GetComponent<NetworkPlayer>()?.CourtEnd ?? (target.forward.z > 0 ? -1 : 1);
            if (previousEnd != end)
                SnapToPlayer();
            CourtFollowView.Apply(GetComponent<Camera>(), player ? player.PresentedPosition : target.position, end, Doubles, Time.unscaledDeltaTime);
        }
        bool Doubles => NetworkMatch.Instance?.Roster?.mode == PlayMode.Doubles;
    }
}
