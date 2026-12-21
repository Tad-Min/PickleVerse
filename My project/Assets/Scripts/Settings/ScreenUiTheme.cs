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
        // PKV Court, the lettering cut from court tape: names, numbers, titles and buttons. It holds capitals only.
        public TMP_FontAsset display;
        [Tooltip("Windows that can open in every scene, kept as prefabs in Prefabs/UI.")]
        public GameObject exitPrompt, roomInvitation, matchSummary, coachingPanel, hitGrade, matchCall, notice, readyCheck;
        public Material panel, quiet, action, background;

        // Colours of the things on a court: carbon paddle face, chalk line, optic ball, flame-tree red.
        public static readonly Color Ink = new Color32(23, 33, 36, 255);
        public static readonly Color Text = new Color32(244, 240, 228, 255);
        public static readonly Color Muted = new Color32(172, 190, 186, 255);
        public static readonly Color Gold = new Color32(243, 233, 48, 255);
        public static readonly Color Mint = Gold;
        public static readonly Color Coral = new Color32(232, 73, 47, 255);
        /// <summary>Coral for text on carbon, light enough to read.</summary>
        public static readonly Color SoftCoral = new Color32(255, 128, 106, 255);
        /// <summary>Rows on a board, and the same row while it is open or chosen.</summary>
        public static readonly Color Carbon = new Color32(38, 54, 58, 255), CarbonLight = new Color32(53, 73, 78, 255);
        /// <summary>Ink that steps back on paper and on score cards.</summary>
        public static readonly Color Faded = new Color32(124, 128, 120, 255);

        /// <summary>Colour of the ball that stands for a rank.</summary>
        public static Color RankColor(string rank)
        {
            switch (rank)
            {
                case "Bạc": return new Color32(190, 202, 206, 255);
                case "Vàng": return new Color32(238, 190, 70, 255);
                case "Bạch Kim": return Text;
                case "Kim Cương": return new Color32(110, 176, 240, 255);
                case "Cao Thủ": return new Color32(255, 118, 92, 255);
                case "Huyền Thoại": return Gold;
                default: return new Color32(236, 164, 98, 255);
            }
        }

        static readonly Color[] Tiles = { new Color32(31, 107, 94, 255), new Color32(28, 93, 168, 255), new Color32(229, 71, 46, 255), new Color32(199, 123, 60, 255), new Color32(176, 74, 102, 255) };
        /// <summary>
        /// Paint the letter tile that stands for a player: first letter, and a colour that stays with the name. Green
        /// is kept for the signed-in player, as on the paddle in the lobby.
        /// </summary>
        public static void Avatar(Transform tile, string player, bool self = false)
        {
            string name = string.IsNullOrWhiteSpace(player) ? "P" : player.Trim();
            int sum = 0;
            foreach (char letter in name)
                sum = (sum * 31 + letter) & 0xffff;
            tile.GetComponent<UnityEngine.UI.Image>().color = self ? Tiles[0] : Tiles[1 + sum % (Tiles.Length - 1)];
            tile.Find("Letter").GetComponent<TMP_Text>().text = name.Substring(0, 1);
        }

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
                Display(label);
            }
            if (!button.GetComponent<UiInteractionVfx>())
                button.gameObject.AddComponent<UiInteractionVfx>();
        }
        /// <summary>Set a one-line label in the court lettering; text that wraps keeps the reading font.</summary>
        public static void Display(TMP_Text label)
        {
            if (!Current || !Current.display || !label || label.textWrappingMode != TextWrappingModes.NoWrap || label.font == Current.display)
                return;
            label.font = Current.display;
            label.fontStyle &= ~(FontStyles.Italic | FontStyles.Bold);
            // Court capitals fill their line less than Arial does at the same size.
            if (label.fontSize < 30)
                label.fontSize *= 1.16f;
        }
        /// <summary>Resolve its Unity component references for screen UI theme.</summary>
        public static void Selection(UnityEngine.UI.Button button, bool active)
        {
            if (!button)
                return;
            var image = button.GetComponent<UnityEngine.UI.Image>();
            if (Current && image)
            {
                image.material = active ? Current.action : Current.panel;
                image.color = Color.white;
            }
            foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
                text.color = active ? Ink : Text;
            var icon = button.transform.Find("Icon");
            if (icon && icon.TryGetComponent<UnityEngine.UI.Image>(out var main))
                main.color = active ? Ink : Text;
            var marker = button.transform.Find("Selection Mark");
            // The chosen tab is the yellow block itself; the old underline would only repeat it.
            if (marker)
                marker.gameObject.SetActive(false);
        }
    }
}
