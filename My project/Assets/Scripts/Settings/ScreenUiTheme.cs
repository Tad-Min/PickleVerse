// Mục đích tệp: thành phần màn hình giao diện Theme.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    [CreateAssetMenu(menuName = "PickleVerse/UI/Screen theme")]
    public sealed class ScreenUiTheme : ScriptableObject
    {
        [Header("Palette and typography")]
        public UiPalette palette = new UiPalette();
        public UiTypeScale typeScale = new UiTypeScale();
        public TMP_FontAsset font, modeFont, matchFont, multiplayerFont, defaultFont, italicFont, boldItalicFont;
        [Header("Materials")]
        public Material panel, quiet, action, background;
        [Serializable]
        struct ButtonPreset
        {
            public UiButtonRole role;
            public ColorBlock colors;
        }
        [SerializeField] ButtonPreset[] buttonStyles = Array.Empty<ButtonPreset>();

        static readonly UiPalette DefaultPalette = new UiPalette();
        static readonly UiTypeScale DefaultTypeScale = new UiTypeScale();
        public static Color Ink => ColorFor(UiColorRole.Ink);
        public static Color Text => ColorFor(UiColorRole.Text);
        public static Color Muted => ColorFor(UiColorRole.Muted);
        public static Color Mint => ColorFor(UiColorRole.Mint);
        public static Color Gold => ColorFor(UiColorRole.Gold);

        static ScreenUiTheme cached;
        public static ScreenUiTheme Current => cached ? cached : (cached = Resources.Load<ScreenUiTheme>("ScreenUiTheme"));

        public static Color ColorFor(UiColorRole role)
        {
            var theme = Current;
            return (theme ? theme.palette : DefaultPalette).Get(role);
        }

        public static float SizeFor(UiTextRole role)
        {
            var theme = Current;
            return (theme ? theme.typeScale : DefaultTypeScale).Get(role);
        }

        public TMP_FontAsset FontFor(UiFontRole role) => role switch
        {
            UiFontRole.Mode => modeFont,
            UiFontRole.Match => matchFont,
            UiFontRole.Multiplayer => multiplayerFont,
            UiFontRole.Default => defaultFont,
            UiFontRole.Italic => italicFont,
            UiFontRole.BoldItalic => boldItalicFont,
            _ => font
        };

        public Material MaterialFor(UiMaterialRole role) => role switch
        {
            UiMaterialRole.Quiet => quiet,
            UiMaterialRole.Action => action,
            UiMaterialRole.Background => background,
            _ => panel
        };

        public bool TryGetButtonColors(UiButtonRole role, out ColorBlock colors)
        {
            foreach (var preset in buttonStyles)
                if (preset.role == role)
                {
                    colors = preset.colors;
                    return true;
                }
            colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.12f, 1.12f),
                selectedColor = new Color(1.08f, 1.08f, 1.08f),
                pressedColor = new Color(.73f, .82f, .90f),
                disabledColor = role == UiButtonRole.Lobby ? new Color(.65f, .69f, .75f) : new Color(.4f, .45f, .54f, .7f),
                colorMultiplier = 1,
                fadeDuration = .12f
            };
            return role == UiButtonRole.Standard || role == UiButtonRole.Lobby;
        }

#if UNITY_EDITOR
        void OnValidate() => UiStyleBindings.QueueEditorRefresh();
#endif

        /// <summary>Reset the cache.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache()
        {
            cached = null;
        }
        /// <summary>Process button style and resolve its Unity component references.</summary>
        public static void ButtonStyle(Button button, bool primary = false, UiButtonRole role = UiButtonRole.Standard)
        {
            var theme = Current;
            if (!theme || !button)
                return;
            var image = button.GetComponent<Image>();
            if (!image)
                image = button.gameObject.AddComponent<Image>();
            image.sprite = null;
            image.material = primary ? theme.action : theme.panel;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
            if (theme.TryGetButtonColors(role, out var colors))
                button.colors = colors;
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = primary ? Ink : Text;
                label.raycastTarget = false;
            }
            if (!button.GetComponent<UiInteractionVfx>())
                button.gameObject.AddComponent<UiInteractionVfx>();
        }
        /// <summary>Resolve its Unity component references for screen UI theme.</summary>
        public static void Selection(Button button, bool active)
        {
            if (!button)
                return;
            var image = button.GetComponent<Image>();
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
