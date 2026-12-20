// Mục đích tệp: thẻ điểm lật của bảng điểm.
// Nhóm chức năng: chuyển động giao diện trong trận. Thẻ gập lại, đổi số ở giữa vòng rồi mở ra.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>A flip card with one number. It folds, changes the number while it is thin, and opens again. It costs nothing at rest.</summary>
    public sealed class HudScoreDigit : MonoBehaviour
    {
        public const float Duration = .3f;
        public RectTransform card;
        public Image face;
        public TMP_Text label;
        public int Value { get; private set; } = -1;
        public int TransitionCount { get; private set; }
        public bool IsAnimating { get; private set; }
        float elapsed;

        /// <summary>Show a number; a change during play flips the card.</summary>
        public void SetValue(int value)
        {
            value = Mathf.Max(0, value);
            if (Value == value)
                return;
            bool first = Value < 0;
            Value = value;
            if (first || !isActiveAndEnabled && !gameObject.activeInHierarchy)
            {
                Rest();
                return;
            }
            elapsed = 0;
            IsAnimating = enabled = true;
            TransitionCount++;
        }
        void Update() => Advance(Time.unscaledDeltaTime);
        public void Advance(float seconds)
        {
            if (!IsAnimating)
                return;
            elapsed += Mathf.Max(0, seconds);
            float t = Mathf.Clamp01(elapsed / Duration);
            if (t >= 1)
            {
                Rest();
                return;
            }
            if (t >= .4f)
                label.SetText("{0:0}", Value);
            float open = t < .4f ? 1 - t / .4f : PaddleButton.Spring((t - .4f) / .6f, 2.2f);
            card.localScale = new Vector3(1, Mathf.Max(.03f, open), 1);
            face.color = Color.Lerp(ScreenUiTheme.Gold, Color.white, t * t);
        }
        void Rest()
        {
            IsAnimating = enabled = false;
            label.SetText("{0:0}", Value);
            card.localScale = Vector3.one;
            face.color = Color.white;
        }
        void OnDisable()
        {
            if (IsAnimating)
                Rest();
        }
    }
}
