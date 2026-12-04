// Mục đích tệp: thành phần giao diện Interaction VFX.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>Animate a sprite sweep inside the control's bounds.</summary>
    [DisallowMultipleComponent]
    public sealed class UiInteractionVfx : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, ISubmitHandler
    {
        Image pulse;
        Selectable control;
        float started = -10, duration;
        static readonly Color Tint = new Color(.9f, .96f, 1, .24f);
        /// <summary>
        /// Initialize the UI interaction VFX when Unity loads the component and resolve its Unity component
        /// references.
        /// </summary>
        void Awake()
        {
            control = GetComponent<Selectable>();
        }
        /// <summary>Handle the pointer entering the control.</summary>
        public void OnPointerEnter(PointerEventData data)
        {
            Trigger(.32f);
        }
        /// <summary>Handle a pointer press.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            Trigger(.42f);
        }
        /// <summary>Handle the submit callback for UI interaction VFX.</summary>
        public void OnSubmit(BaseEventData data)
        {
            Trigger(.42f);
        }
        /// <summary>Attach the required component for UI interaction VFX.</summary>
        void Trigger(float seconds)
        {
            if (control && !control.IsInteractable())
                return;
            if (!pulse)
            {
                var go = new GameObject("Interaction Light", typeof(RectTransform), typeof(RectMask2D));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                go.AddComponent<Canvas>(); // isolate the short sweep from the static screen geometry
                pulse = UiImageFactory.Create("Sweep", r, Resources.Load<Sprite>("UiSprites/InteractionSweep"));
            }
            started = Time.unscaledTime;
            duration = seconds;
            pulse.enabled = true;
            SetProgress(0);
        }
        /// <summary>Update the UI interaction VFX once per rendered frame and update the progress.</summary>
        void Update()
        {
            if (!pulse || !pulse.enabled)
                return;
            float t = (Time.unscaledTime - started) / duration;
            if (t >= 1)
                pulse.enabled = false;
            else SetProgress(t);
        }

        void SetProgress(float progress)
        {
            float center = Mathf.Lerp(-.35f, 1.35f, progress);
            var rect = pulse.rectTransform;
            rect.anchorMin = new Vector2(center - .2f, 0);
            rect.anchorMax = new Vector2(center + .2f, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            pulse.color = new Color(Tint.r, Tint.g, Tint.b, Tint.a * Mathf.Sin(progress * Mathf.PI));
        }
        /// <summary>Deactivate the UI interaction VFX when Unity disables the component.</summary>
        void OnDisable()
        {
            if (pulse)
                pulse.enabled = false;
        }
    }
}
