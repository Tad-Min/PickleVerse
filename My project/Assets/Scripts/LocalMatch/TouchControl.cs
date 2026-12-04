// Mục đích tệp: thành phần cảm ứng Control.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    public interface IMatchTouchInput
    {
        int TouchShotMask { get; set; }
        Vector2 TouchMovement { get; set; }
        bool TouchRun { get; set; }
    }
    public sealed class TouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler, IInitializePotentialDragHandler, ICanvasRaycastFilter
    {
        public BotMatch match;
        public IMatchTouchInput Input { get; set; }
        IMatchTouchInput Target => Input ?? match;
        public int shotMask;
        public bool joystick, modifier, sprint;
        public RectTransform knob;
        public MobileTouchPad Pad { get; set; }
        int pointer = int.MinValue;
        bool active;
        Vector2 baseSize;
        /// <summary>Activate the touch control when Unity enables the component and apply the settings.</summary>
        void OnEnable()
        {
            if (Application.isPlaying)
            {
                GameSettings.Changed += ApplySettings;
                ApplySettings();
            }
        }
        /// <summary>Apply the settings.</summary>
        public void ApplySettings()
        {
            if (Pad)
                return;
            var rect = (RectTransform)transform;
            if (baseSize == Vector2.zero)
                baseSize = rect.sizeDelta;
            int index = joystick ? 0 : shotMask == 1 ? 1 : shotMask == 2 ? 2 : shotMask == 4 ? 3 : shotMask == 3 ? 4 : shotMask == 5 ? 5 : shotMask == 6 ? 6 : shotMask == 8 ? 7 : 8;
            var settings = GameSettings.Current;
            Vector2 position = settings.touchPositions[index];
            if (settings.leftHanded)
                position.x = 1 - position.x;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.Scale(position, ((RectTransform)rect.parent).rect.size);
            rect.sizeDelta = baseSize * settings.touchScale;
            var group = GetComponent<CanvasGroup>();
            if (!group)
                group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = settings.touchOpacity;
            var hint = rect.parent.Find("MoveLabel");
            if (hint)
                hint.gameObject.SetActive(false);
            if (!joystick)
            {
                var label = GetComponentInChildren<TMPro.TMP_Text>();
                if (label)
                    label.text = new[] { "Drive", "Dink", "Volley", "Drop", "Smash", "Reset", "Lực", "Chéo" }[index - 1];
            }
        }
        /// <summary>Refresh the current touch control interaction and display state.</summary>
        void Update()
        {
            if (modifier && active && (Target == null || (Target.TouchShotMask & shotMask) == 0))
            {
                active = false;
                GetComponent<Image>().color = new Color(.07f, .16f, .21f, .9f);
            }
        }
        /// <summary>Handle a pointer press and resolve its Unity component references.</summary>
        public void OnPointerDown(PointerEventData e)
        {
            if (Pad)
            {
                Pad.Down(this, e);
                return;
            }
            if (pointer != int.MinValue)
                return;
            if (Target == null)
                return;
            if (modifier)
            {
                active = !active;
                if (active)
                    Target.TouchShotMask |= shotMask;
                else Target.TouchShotMask &= ~shotMask;
                var image = GetComponent<Image>();
                if (image)
                    image.color = active ? new Color(.1f, .65f, .5f, .95f) : new Color(.07f, .16f, .21f, .9f);
                return;
            }
            pointer = e.pointerId;
            if (joystick)
                OnDrag(e);
            else Target.TouchShotMask |= shotMask;
        }
        /// <summary>Process the current pointer drag position and update the point.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (Pad)
            {
                Pad.Drag(this, e);
                return;
            }
            if (!joystick || e.pointerId != pointer || Target == null)
                return;
            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var point);
            point -= rect.rect.center;
            Vector2 value = point / (rect.rect.width * .42f);
            var settings = GameSettings.Current;
            float magnitude = value.magnitude;
            value = magnitude <= settings.deadzone ? Vector2.zero : value.normalized * Mathf.InverseLerp(settings.deadzone, 1, magnitude);
            Target.TouchMovement = Vector2.ClampMagnitude(value, 1);
            if (knob)
                knob.anchoredPosition = Target.TouchMovement * (rect.rect.width * .32f);
        }
        /// <summary>Handle a pointer release.</summary>
        public void OnPointerUp(PointerEventData e)
        {
            if (Pad)
            {
                Pad.Up(this, e);
                return;
            }
            if (e.pointerId != pointer)
                return;
            Clear();
        }
        /// <summary>Finish tracking the pointer drag.</summary>
        public void OnEndDrag(PointerEventData e)
        {
            if (Pad)
            {
                Pad.Up(this, e, true);
                return;
            }
            if (e.pointerId == pointer)
                Clear();
        }
        /// <summary>Handle the initialize potential drag callback and update the use drag threshold.</summary>
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (Pad)
                e.useDragThreshold = false;
        }
        /// <summary>Check whether the raycast location is valid.</summary>
        public bool IsRaycastLocationValid(Vector2 point, Camera camera) => !Pad || Pad.Hit(this, point, camera);
        /// <summary>Clear the touch control state.</summary>
        void Clear()
        {
            pointer = int.MinValue;
            if (Target == null)
                return;
            if (joystick)
            {
                Target.TouchMovement = Vector2.zero;
                Target.TouchRun = false;
                if (knob)
                    knob.anchoredPosition = Vector2.zero;
            }
            else Target.TouchShotMask &= ~shotMask;
        }
        /// <summary>Deactivate the touch control when Unity disables the component and update the changed.</summary>
        void OnDisable()
        {
            GameSettings.Changed -= ApplySettings;
            if (Pad)
                Pad.CancelAll();
            Clear();
            if (modifier && Target != null)
            {
                Target.TouchShotMask &= ~shotMask;
                active = false;
            }
        }
    }
}
