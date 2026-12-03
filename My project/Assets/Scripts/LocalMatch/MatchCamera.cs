// Mục đích tệp: thành phần trận đấu camera.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
namespace PickleVerse.LocalMatch
{
    public sealed class MatchCamera : MonoBehaviour
    {
        public MatchActor player;
        public float height => CourtFollowView.Height;
        public float followDistance => CourtFollowView.Distance;
        public float pitch => DesiredRotation.eulerAngles.x;
        public float fieldOfView
        {
            get
            {
                CourtFollowView.Frame(DesiredPosition, player.transform.position, player.end, false, CourtFollowView.FeetLine, out _, out var fov);
                return fov;
            }
        }
        public Vector3 DesiredPosition => CourtFollowView.Position(player.transform.position, player.end);
        public Quaternion DesiredRotation
        {
            get
            {
                CourtFollowView.Frame(DesiredPosition, player.transform.position, player.end, false, CourtFollowView.FeetLine, out var rotation, out _);
                return rotation;
            }
        }
        /// <summary>Activate the match camera when Unity enables the component.</summary>
        void OnEnable()
        {
            if (player)
                SnapToPlayer();
        }
        /// <summary>Process snap to player and resolve its Unity component references.</summary>
        public void SnapToPlayer()
        {
            if (!player)
                return;
            CourtFollowView.Apply(GetComponent<Camera>(), player.transform.position, player.end, false, 0, true);
        }
        /// <summary>Update the match camera after the frame's regular updates and resolve its Unity component references.</summary>
        void LateUpdate()
        {
            if (!player)
                return;
            CourtFollowView.Apply(GetComponent<Camera>(), player.transform.position, player.end, false, Time.unscaledDeltaTime);
        }
    }
}
