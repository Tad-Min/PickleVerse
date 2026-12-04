// Mục đích tệp: thành phần tài khoản đầu vào Focus.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.FrontEnd
{
    public sealed class AccountInputFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        public GameObject indicator;
        /// <summary>Handle the select callback and update object visibility.</summary>
        public void OnSelect(BaseEventData data) { if (indicator) indicator.SetActive(true); }
        /// <summary>Handle the deselect callback and update object visibility.</summary>
        public void OnDeselect(BaseEventData data) { if (indicator) indicator.SetActive(false); }
        /// <summary>Deactivate the account input focus when Unity disables the component and update object visibility.</summary>
        void OnDisable() { if (indicator) indicator.SetActive(false); }
    }
}
