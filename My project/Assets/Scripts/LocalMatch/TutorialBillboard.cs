// Mục đích tệp: thành phần hướng dẫn Billboard.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    public sealed class TutorialBillboard : MonoBehaviour
    {
        public Camera view;
        /// <summary>Update the tutorial billboard after the frame's regular updates and update the rotation.</summary>
        void LateUpdate()
        {
            if (view)
                transform.rotation = Quaternion.LookRotation(transform.position - view.transform.position);
        }
    }
}
