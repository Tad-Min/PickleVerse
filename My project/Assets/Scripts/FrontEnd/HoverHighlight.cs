// Mục đích tệp: thành phần Hover Highlight.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.FrontEnd
{
    public sealed class HoverHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject hoverVisuals;
        /// <summary>Activate the hover highlight when Unity enables the component.</summary>
        void OnEnable()
        {
            SetHovered(false);
        }
        /// <summary>Deactivate the hover highlight when Unity disables the component.</summary>
        void OnDisable()
        {
            SetHovered(false);
        }
        /// <summary>Handle the pointer entering the control.</summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);
        }
        /// <summary>Handle the pointer leaving the control.</summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);
        }
        /// <summary>Set the hovered flag.</summary>
        void SetHovered(bool hovered)
        {
            if (hoverVisuals)
                hoverVisuals.SetActive(hovered);
        }
    }
}
