// Mục đích tệp: thành phần màn hình giao diện Theme.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;

namespace PickleVerse.Settings
{
    [CreateAssetMenu(menuName = "PickleVerse/UI/Screen theme")]
    public sealed class ScreenUiTheme : ScriptableObject
    {
        public TMP_FontAsset font;
        public Material panel, quiet, action, background;

        public static readonly Color Ink = new Color32(20, 30, 47, 255);
        public static readonly Color Text = new Color32(241, 245, 255, 255);
        public static readonly Color Muted = new Color32(164, 181, 207, 255);
        public static readonly Color Mint = new Color32(143, 233, 216, 255);
        public static readonly Color Gold = new Color32(232, 205, 158, 255);

        static ScreenUiTheme cached;
        public static ScreenUiTheme Current => cached ? cached : (cached = Resources.Load<ScreenUiTheme>("ScreenUiTheme"));

        /// <summary>Reset the cache.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache()
        {
            cached = null;
        }
        /// <summary>Process button style and resolve its Unity component references.</summary>
        public static void ButtonStyle(UnityEngine.UI.Button button, bool primary = false)
        {
            var theme = Current;
            if (!theme || !button)
                return;
            var image = button.GetComponent<UnityEngine.UI.Image>();
            if (!image)
                image = button.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = null;
            image.material = primary ? theme.action : theme.panel;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
            button.colors = new UnityEngine.UI.ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.12f, 1.12f),
                selectedColor = new Color(1.08f, 1.08f, 1.08f),
                pressedColor = new Color(.73f, .82f, .90f),
                disabledColor = new Color(.4f, .45f, .54f, .7f),
                colorMultiplier = 1,
                fadeDuration = .12f
            };
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = primary ? Ink : Text;
                label.raycastTarget = false;
            }
            if (!button.GetComponent<UiInteractionVfx>())
                button.gameObject.AddComponent<UiInteractionVfx>();
        }
        /// <summary>Resolve its Unity component references for screen UI theme.</summary>
        public static void Selection(UnityEngine.UI.Button button, bool active)
        {
            if (!button)
                return;
            var image = button.GetComponent<UnityEngine.UI.Image>();
            if (Current && image)
            {
                image.material = active ? Current.panel : Current.quiet;
                image.color = Color.white;
            }
            foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
                text.color = active ? Gold : Muted;
            var marker = button.transform.Find("Selection Mark");
            if (marker)
                marker.gameObject.SetActive(active);
        }
    }
}
