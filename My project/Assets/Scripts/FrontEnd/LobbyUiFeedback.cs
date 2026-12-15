// Mục đích tệp: thành phần sảnh giao diện Feedback.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;
namespace PickleVerse.FrontEnd
{
    /// <summary>Only decorative children move. The button and its touch target stay still.</summary>
    public sealed class LobbyUiFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform symbol, sweep;
        public UnityEngine.UI.Image accent, sweepImage;
        public bool keepFocus;
        UnityEngine.UI.Selectable button;
        bool hover, selected, pressed;
        float amount, pulse = 1, symbolScale = 1;
        /// <summary>
        /// Initialize the lobby UI feedback when Unity loads the component and resolve its Unity component
        /// references.
        /// </summary>
        void Awake()
        {
            button = GetComponent<UnityEngine.UI.Selectable>();
        }
        /// <summary>Handle the pointer entering the control and update the hover.</summary>
        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            pulse = 0;
        }
        /// <summary>Handle the pointer leaving the control and update the hover.</summary>
        public void OnPointerExit(PointerEventData e)
        {
            hover = pressed = false;
        }
        /// <summary>Handle a pointer press and update the pressed.</summary>
        public void OnPointerDown(PointerEventData e)
        {
            pressed = true;
            pulse = 0;
        }
        /// <summary>Handle a pointer release and update the pressed.</summary>
        public void OnPointerUp(PointerEventData e)
        {
            pressed = false;
        }
        /// <summary>Handle the select callback and update the selected.</summary>
        public void OnSelect(BaseEventData e)
        {
            selected = true;
            pulse = 0;
        }
        /// <summary>Handle the deselect callback and update the selected.</summary>
        public void OnDeselect(BaseEventData e)
        {
            selected = pressed = false;
        }
        /// <summary>Update the lobby UI feedback once per rendered frame and update the amount.</summary>
        void Update()
        {
            bool active = button && button.IsInteractable() && (hover || selected || keepFocus);
            float next = Mathf.MoveTowards(amount, active ? 1 : 0, Time.unscaledDeltaTime * 9);
            if (!Mathf.Approximately(next, amount))
            {
                amount = next;
                if (accent)
                {
                    var c = accent.color;
                    c.a = .85f * amount;
                    accent.color = c;
                }
            }
            float scale = pressed ? .93f : 1 + .045f * amount;
            if (symbol && !Mathf.Approximately(symbolScale, scale))
            {
                symbolScale = scale;
                symbol.localScale = Vector3.one * scale;
            }
            if (pulse < 1)
            {
                pulse = Mathf.Min(1, pulse + PickleVerse.Settings.UiInteractionVfx.AnimationStep / .32f);
                if (sweep)
                {
                    float w = ((RectTransform)transform).rect.width;
                    sweep.anchoredPosition = new Vector2(Mathf.Lerp(-w, w, pulse), 0);
                }
                if (sweepImage)
                {
                    var c = sweepImage.color;
                    c.a = Mathf.Sin(pulse * Mathf.PI) * .22f;
                    sweepImage.color = c;
                }
            }
        }
        /// <summary>Deactivate the lobby UI feedback when Unity disables the component and update the hover.</summary>
        void OnDisable()
        {
            hover = selected = pressed = false;
            amount = 0;
            pulse = 1;
            symbolScale = 1;
            if (symbol)
                symbol.localScale = Vector3.one;
            if (accent)
            {
                var c = accent.color;
                c.a = 0;
                accent.color = c;
            }
            if (sweepImage)
            {
                var c = sweepImage.color;
                c.a = 0;
                sweepImage.color = c;
            }
        }
    }
}

