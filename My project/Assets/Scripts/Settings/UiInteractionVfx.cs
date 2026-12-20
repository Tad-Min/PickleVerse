// Mục đích tệp: thành phần giao diện Interaction VFX.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>Give existing controls a short press and release, including when time is paused.</summary>
    [DisallowMultipleComponent]
    public sealed class UiInteractionVfx : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        const float Duration = .16f;
        // A single delayed frame must not skip the pressed pose or the release.
        public static float AnimationStep => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        Selectable control;
        bool bound;
        Coroutine feedback;
        Vector3 rest;

        void Awake() => control = GetComponent<Selectable>();

        // Only for fixed commands, after their listeners are installed. Dynamic list rows
        // keep their own onClick event so a reused row never invokes a stale command.
        public static void BindNavigation(MonoBehaviour owner, Button button)
        {
            if (!button) return;
            if (button.TryGetComponent<UiInteractionVfx>(out var fx))
            {
                if (fx.bound) return;
                fx.bound = true;
            }
            var command = button.onClick;
            var target = button.transform;
            var scale = target.localScale;
            bool animating = false;
            // A paddle plays its own swing and answers at the hit; every other control dips for a moment first.
            var paddle = button.GetComponentInChildren<PaddleButton>(true);
            float wait = paddle ? PaddleButton.ContactTime : Duration;
            IEnumerator Activate()
            {
                animating = true;
                if (paddle)
                    paddle.Answer();
                for (float time = 0; time < wait; time += AnimationStep)
                {
                    if (!button || !button.isActiveAndEnabled) break;
                    if (!paddle)
                        target.localScale = scale * PressScale(time);
                    yield return null;
                }
                animating = false;
                if (!button) yield break;
                target.localScale = scale;
                if (button.isActiveAndEnabled && button.IsInteractable())
                    command.Invoke();
            }
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                if (!animating && owner && owner.isActiveAndEnabled && button.IsInteractable())
                    owner.StartCoroutine(Activate());
            });
        }

        static float PressScale(float time)
        {
            if (time < .05f) return Mathf.SmoothStep(1, .958f, time / .05f);
            if (time < .118f) return Mathf.SmoothStep(.958f, 1.009f, (time - .05f) / .068f);
            return Mathf.SmoothStep(1.009f, 1, (time - .118f) / (Duration - .118f));
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) Trigger();
        }

        public void OnSubmit(BaseEventData data) => Trigger();

        void Trigger()
        {
            if (bound || !isActiveAndEnabled || !control || !control.IsInteractable()) return;
            if (feedback != null) StopCoroutine(feedback);
            else rest = transform.localScale;
            feedback = StartCoroutine(Pulse());
        }

        IEnumerator Pulse()
        {
            for (float time = 0; time < Duration; time += AnimationStep)
            {
                transform.localScale = rest * PressScale(time);
                yield return null;
            }
            transform.localScale = rest;
            feedback = null;
        }

        void OnDisable()
        {
            if (feedback == null) return;
            StopCoroutine(feedback);
            transform.localScale = rest;
            feedback = null;
        }
    }
}
