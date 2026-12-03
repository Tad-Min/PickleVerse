// Mục đích tệp: thành phần giao diện Button chuyển động.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>Subtle input feedback without moving the button's hit area or rebuilding its layout.</summary>
    public sealed class UiButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Graphic focus;
        public RectTransform symbol;
        public bool keepFocus;
        Selectable button;
        bool hover, selected;
        float amount;
        /// <summary>
        /// Initialize the UI button motion when Unity loads the component and resolve its Unity component
        /// references.
        /// </summary>
        void Awake()
        {
            button = GetComponent<Selectable>();
        }
        /// <summary>Handle the pointer entering the control and update the hover.</summary>
        public void OnPointerEnter(PointerEventData data)
        {
            hover = true;
        }
        /// <summary>Handle the pointer leaving the control and update the hover.</summary>
        public void OnPointerExit(PointerEventData data)
        {
            hover = false;
        }
        /// <summary>Handle the select callback and update the selected.</summary>
        public void OnSelect(BaseEventData data)
        {
            selected = true;
        }
        /// <summary>Handle the deselect callback and update the selected.</summary>
        public void OnDeselect(BaseEventData data)
        {
            selected = false;
        }
        /// <summary>Update the UI button motion once per rendered frame and update the amount.</summary>
        void Update()
        {
            float target = button && button.IsInteractable() && (hover || selected || keepFocus) ? 1 : 0;
            float next = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 8);
            if (Mathf.Approximately(next, amount))
                return;
            amount = next;
            if (focus)
            {
                var tint = focus.color;
                tint.a = amount;
                focus.color = tint;
            }
            if (symbol)
                symbol.localScale = Vector3.one * (1 + .06f * amount);
        }
        /// <summary>Deactivate the UI button motion when Unity disables the component and update the hover.</summary>
        void OnDisable()
        {
            hover = selected = false;
            amount = 0;
            if (symbol)
                symbol.localScale = Vector3.one;
            if (focus)
            {
                var tint = focus.color;
                tint.a = 0;
                focus.color = tint;
            }
        }
    }
}
