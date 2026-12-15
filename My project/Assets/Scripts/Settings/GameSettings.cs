// Mục đích tệp: thành phần Game cài đặt.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PickleVerse.Settings
{
    public enum GameAction { Forward, Backward, Left, Right, Run, Drive, Dink, Volley, Power, Cross, CancelShot, Help, Continue, Settings }
    /// <summary>How the player hits on desktop. Stored as an int in <see cref="SettingsData.controlScheme"/>.</summary>
    public enum ControlScheme { Keyboard = 0, Mouse = 1 }
    /// <summary>Desktop presentation. Stored as an int so new modes never break saved preferences.</summary>
    public enum DisplayMode { Windowed = 0, Fullscreen = 1, Borderless = 2 }

    [Serializable]
    public sealed class SettingsData
    {
        public const float MinimumRenderScale = .5f, LowRenderScale = .7f, MaximumRenderScale = 1.25f;
        public int version = 5;
        public float master = 1, music = .8f, effects = 1;
        public int graphics = 2, fps = 60, msaa = 4;
        public float renderScale = 1;
        public bool shadows = true, vsync;
        public float touchScale = 1, touchOpacity = .85f, deadzone = .08f, sprintThreshold = .88f;
        public bool leftHanded;
        // Borderless matches the player's original FullScreenWindow start-up. 0×0 picks the largest window that fits.
        public int displayMode = (int)DisplayMode.Borderless;
        public int windowWidth, windowHeight;
        // Keyboard (J/K/L shot keys) is the default; Mouse aims with the cursor and hits with the mouse buttons.
        public int controlScheme = (int)ControlScheme.Keyboard;
        public int[] keys;
        public Vector2[] touchPositions;

        /// <summary>Return the defaults for settings data.</summary>
        public static SettingsData Defaults()
        {
            var d = new SettingsData();
            d.keys = new[] { Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.J, Key.K, Key.L, Key.U, Key.I, Key.Backspace, Key.F1, Key.Enter, Key.Escape }.Select(k => (int)k).ToArray();
            d.touchPositions = new[] { new Vector2(.103f, .245f), new Vector2(.758f, .286f), new Vector2(.746f, .554f), new Vector2(.895f, .727f), new Vector2(.899f, .245f), new Vector2(.858f, .165f), new Vector2(.772f, .165f), new Vector2(.944f, .245f), new Vector2(.858f, .245f) };
            return d;
        }
        /// <summary>Copy the settings data.</summary>
        public SettingsData Copy() => JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(this));
        /// <summary>Compute the key for the supplied action.</summary>
        public Key KeyFor(GameAction action) => (Key)keys[(int)action];
        public DisplayMode Display => (DisplayMode)displayMode;
        public ControlScheme Scheme => (ControlScheme)controlScheme;
        /// <summary>Set the preset.</summary>
        public void SetPreset(int preset)
        {
            graphics = Mathf.Clamp(preset, 0, 2);
            renderScale = new[] { LowRenderScale, .85f, 1f }[graphics];
            msaa = new[] { 1, 2, 4 }[graphics];
        }
        /// <summary>Validate the settings data.</summary>
        public void Validate()
        {
            var defaults = Defaults();
            bool migrateTouch = version < 3 && touchPositions != null && touchPositions.Length == 9;
            if (keys?.Length == defaults.keys.Length + 1)
                keys = keys.Where((_, index) => index != (int)GameAction.Help).ToArray();
            if (keys == null || keys.Length != defaults.keys.Length)
                keys = defaults.keys;
            if (touchPositions == null || touchPositions.Length != 9)
                touchPositions = defaults.touchPositions;
            if (migrateTouch)
            {
                var old = version < 2 ? new[] { new Vector2(.08f, .15f), new Vector2(.944f, .085f), new Vector2(.858f, .085f), new Vector2(.772f, .085f) } :
                    new[] { new Vector2(.14f, .277f), new Vector2(.846f, .277f), new Vector2(.683f, .405f), new Vector2(.851f, .541f) };
                for (int i = 0; i < 4; i++)
                    touchPositions[i] = defaults.touchPositions[i] + (touchPositions[i] - old[i]);
                touchPositions[4] = defaults.touchPositions[4]; // Former standalone Drop is now the sprint target.
            }
            version = 5;
            if (controlScheme != (int)ControlScheme.Mouse)
                controlScheme = (int)ControlScheme.Keyboard;
            int settingsIndex = (int)GameAction.Settings;
            keys[settingsIndex] = (int)Key.Escape;
            if (keys.Distinct().Count() != keys.Length || keys.Any(key => !Enum.IsDefined(typeof(Key), key) || key == (int)Key.None))
                keys = defaults.keys;
            master = Mathf.Clamp01(master);
            music = Mathf.Clamp01(music);
            effects = Mathf.Clamp01(effects);
            graphics = Mathf.Clamp(graphics, 0, 2);
            renderScale = Mathf.Clamp(renderScale, MinimumRenderScale, MaximumRenderScale);
            if (msaa != 1 && msaa != 2 && msaa != 4)
                msaa = 4;
            if (fps != 30 && fps != 60 && fps != 120)
                fps = 60;
            if (displayMode < (int)DisplayMode.Windowed || displayMode > (int)DisplayMode.Borderless)
                displayMode = (int)DisplayMode.Borderless;
            if (windowWidth < WindowSizes.MinimumWidth || windowHeight < WindowSizes.MinimumHeight || windowWidth > 7680 || windowHeight > 4320)
                windowWidth = windowHeight = 0;
            touchScale = Mathf.Clamp(touchScale, .75f, 1.4f);
            touchOpacity = Mathf.Clamp(touchOpacity, .35f, 1);
            deadzone = Mathf.Clamp(deadzone, .02f, .25f);
            sprintThreshold = Mathf.Clamp(sprintThreshold, .7f, .98f);
            for (int i = 0; i < touchPositions.Length; i++)
                touchPositions[i] = new Vector2(Mathf.Clamp(touchPositions[i].x, .04f, .96f), Mathf.Clamp(touchPositions[i].y, .05f, .8f));
        }
    }

    public static class GameSettings
    {
        public const string PreferenceKey = "PKV.Settings.v1";
        static SettingsData current;
        public static event Action Changed;
        public static SettingsData Current
        {
            get
            {
                if (current == null)
                    Reload();
                return current;
            }
        }
        /// <summary>Reload the game settings.</summary>
        public static void Reload()
        {
            try
            {
                current = JsonUtility.FromJson<SettingsData>(PlayerPrefs.GetString(PreferenceKey, ""));
            }
            catch
            {
                current = null;
            }
            if (current == null)
                current = SettingsData.Defaults();
            current.Validate();
        }
        /// <summary>Commit the game settings state.</summary>
        public static void Commit(SettingsData settings)
        {
            current = settings.Copy();
            current.Validate();
            PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(current));
            PlayerPrefs.Save();
            SettingsRuntime.Apply(current);
            Changed?.Invoke();
        }
        /// <summary>Create the action name for game settings.</summary>
        public static string ActionName(GameAction action) => new[] { "Tiến lên", "Lùi", "Sang trái", "Sang phải", "Chạy", "Đánh bạt / Giao bóng", "Bóng ngắn", "Vô lê", "Tăng lực", "Đánh chéo", "Hủy chọn cú", "Hướng dẫn", "Tiếp tục / Bỏ qua giới thiệu", "Mở cài đặt (cố định)" }[(int)action];
        /// <summary>Return the key name for game settings.</summary>
        public static string KeyName(Key key) => key == Key.LeftShift ? "Shift trái" : key == Key.RightShift ? "Shift phải" : key == Key.Space ? "Space" : key.ToString();
        /// <summary>Attempt to bind the data and report whether it succeeds.</summary>
        public static bool TryBind(SettingsData data, GameAction action, Key key, out string error)
        {
            error = "";
            if (action == GameAction.Settings || key == Key.None || key == Key.Escape)
            {
                error = "Esc được giữ để mở/đóng cài đặt.";
                return false;
            }
            int conflict = Array.IndexOf(data.keys, (int)key);
            if (conflict >= 0 && conflict != (int)action)
            {
                error = "Phím này đang dùng cho: " + ActionName((GameAction)conflict);
                return false;
            }
            data.keys[(int)action] = (int)key;
            return true;
        }
    }

    public static class GameControls
    {
        /// <summary>
        /// True when shots use the mouse: the setting is Mouse and the platform has one. WASD and Shift still move;
        /// the J/K/L shot keys are then ignored, so each scheme has one way to hit.
        /// </summary>
        public static bool MouseAim => MouseAimFor(GameSettings.Current, Application.isMobilePlatform);
        /// <summary>Whether the supplied settings select mouse shots on a platform with or without touch only.</summary>
        public static bool MouseAimFor(SettingsData settings, bool mobile) => !mobile && settings != null && settings.Scheme == ControlScheme.Mouse;
        /// <summary>The name of a control scheme as the settings and help show it.</summary>
        public static string SchemeName(ControlScheme scheme) => scheme == ControlScheme.Mouse ? "Chuột" : "Bàn phím";
        /// <summary>One-line summary of the mouse shot controls for hints and the settings page.</summary>
        public const string MouseSummary = "Di chuột: ngắm đích • Giữ chuột trái: đánh mạnh • Giữ chuột phải: đánh mềm • Thả để vung • Chuột giữa: đặt lại đích";
        /// <summary>The shot lines of the in-match help for the active scheme; movement and Esc lines stay with the caller.</summary>
        public static string ShotHelp()
        {
            if (MouseAim)
                return "Di chuột để ngắm điểm rơi • Giữ chuột trái: đánh mạnh (đánh bạt, vô lê, đập bóng)\n" +
                       "Giữ chuột phải: đánh mềm (bóng ngắn, bỏ nhỏ, hãm bóng, lốp bóng khi ngắm sâu)\n" +
                       "Giữ lâu để tăng lực, thả để vung • Nút kia hoặc " + KeyLabel(GameAction.CancelShot) + " hủy • Chuột giữa đặt lại đích";
            return KeyLabel(GameAction.Drive) + " Đánh bạt/giao bóng | " + KeyLabel(GameAction.Dink) + " Dink | " + KeyLabel(GameAction.Volley) + " Volley\n" +
                   KeyLabel(GameAction.Drive) + "+" + KeyLabel(GameAction.Dink) + " Drop | " + KeyLabel(GameAction.Drive) + "+" + KeyLabel(GameAction.Volley) + " Smash | " + KeyLabel(GameAction.Dink) + "+" + KeyLabel(GameAction.Volley) + " Reset\n" +
                   KeyLabel(GameAction.Power) + " tăng lực • " + KeyLabel(GameAction.Cross) + " đánh chéo • Giữ chọn, thả để đánh";
        }
        /// <summary>The key name bound to an action.</summary>
        static string KeyLabel(GameAction action) => GameSettings.KeyName(GameSettings.Current.KeyFor(action));
        /// <summary>Check the held condition for the action.</summary>
        public static bool Held(GameAction action)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return false;
            var key = GameSettings.Current.KeyFor(action);
            return keyboard[key].isPressed || (action == GameAction.Run && key == Key.LeftShift && !GameSettings.Current.keys.Contains((int)Key.RightShift) && keyboard.rightShiftKey.isPressed);
        }
        /// <summary>Check the pressed condition for the action.</summary>
        public static bool Pressed(GameAction action) => Keyboard.current != null && Keyboard.current[GameSettings.Current.KeyFor(action)].wasPressedThisFrame;
        public static int ShotMask => MouseAim ? 0 : (Held(GameAction.Drive) ? 1 : 0) | (Held(GameAction.Dink) ? 2 : 0) | (Held(GameAction.Volley) ? 4 : 0) | (Held(GameAction.Power) ? 8 : 0) | (Held(GameAction.Cross) ? 16 : 0);
        public static int TapMask => MouseAim ? 0 : (Pressed(GameAction.Drive) && !Held(GameAction.Drive) ? 1 : 0) | (Pressed(GameAction.Dink) && !Held(GameAction.Dink) ? 2 : 0) | (Pressed(GameAction.Volley) && !Held(GameAction.Volley) ? 4 : 0);
        /// <summary>Calculate the shot keys from the supplied state.</summary>
        public static string ShotKeys(int mask)
        {
            GameAction[] actions = { GameAction.Drive, GameAction.Dink, GameAction.Volley, GameAction.Power, GameAction.Cross };
            return string.Join(" + ", Enumerable.Range(0, 5).Where(i => (mask & (1 << i)) != 0).Select(i => GameSettings.KeyName(GameSettings.Current.KeyFor(actions[i]))));
        }
    }
}
