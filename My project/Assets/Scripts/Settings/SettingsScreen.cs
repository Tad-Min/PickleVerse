// Mục đích tệp: điều khiển màn cài đặt.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Giao diện dựng sẵn trong Prefabs/UI/Settings Panel.prefab; mã ở đây đổ dữ liệu và nhận thao tác.
using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    public sealed class SettingsScreen : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the Settings Panel prefab.")]
        public RectTransform safeArea;
        public Camera previewCamera;

        const int TabCount = 5, DisplayTab = 4;
        static readonly int[] Rates = { 30, 60, 120 }, Samples = { 1, 2, 4 };
        // Power and Cross are holds of the touch layout; they have no key of their own on this page.
        static readonly GameAction[] Keys = { GameAction.Forward, GameAction.Backward, GameAction.Left, GameAction.Right, GameAction.Run, GameAction.Drive,
            GameAction.Dink, GameAction.Volley, GameAction.Power, GameAction.Cross, GameAction.CancelShot, GameAction.Help, GameAction.Continue, GameAction.Settings };

        public SettingsData Draft { get; private set; }
        public bool Dirty { get; private set; }
        public bool Capturing => bindingAction >= 0;
        /// <summary>The named pieces of the panel.</summary>
        public UiParts Panel => panel ? panel : panel = safeArea.GetComponent<UiParts>();
        public RectTransform TouchBoard { get; private set; }
        public bool Confirming => Panel.Find("Confirm").gameObject.activeSelf;

        UiParts panel;
        UiRows keyRows;
        TouchLayoutHandle[] handles;
        SettingsData baseline;
        int bindingAction = -1, captureFrame;
        bool refreshing, operation;
        Action confirmed;
        Vector2Int[] windowSizes = Array.Empty<Vector2Int>();

        void Awake()
        {
            SettingsOverlay.AttachStandalone();
            baseline = GameSettings.Current.Copy();
            Draft = baseline.Copy();
            var canvas = GetComponent<Canvas>();
            var camera = Camera.main;
            if (camera && camera != previewCamera)
            {
                if (previewCamera)
                    previewCamera.gameObject.SetActive(false);
                // Drawn by the camera, the text would take the render scale of the 3D view and blur at a low one.
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            if (!EventSystem.current)
            {
                var events = new GameObject("Settings EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(events, gameObject.scene);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            TouchBoard = (RectTransform)Panel.Find("Touch Board");
            handles = TouchBoard.GetComponentsInChildren<TouchLayoutHandle>(true);
            foreach (var handle in handles)
                handle.screen = this;
            keyRows = new UiRows(Panel.Part("Key Row"));
            var monitor = DesktopWindow.MonitorSize;
            windowSizes = WindowSizes.Choices(monitor.x, monitor.y);
            Bind();
            ShowHost();
            Refresh();
            ShowTab(0);
        }
        void Bind()
        {
            for (int i = 0; i < TabCount; i++)
            {
                int tab = i;
                Panel.Click("Tab " + (i + 1), () => ShowTab(tab));
            }
            Panel.Show("Tab " + (DisplayTab + 1), DesktopWindow.Supported || Application.isEditor);
            Panel.Click("Close", RequestClose);
            Panel.Click("Restore", RestoreDefaults);
            Panel.Click("Undo", Discard);
            Panel.Click("Apply", Apply);
            Panel.Click("Resume", Resume);
            Panel.Click("Leave", LeaveMatch);
            Panel.Click("Account", SignOut);
            Panel.Click("Quit", QuitGame);
            Panel.Click("Confirm Yes", AcceptConfirm);
            Panel.Click("Confirm No", CancelConfirm);
            Panel.Click("Capture Cancel", CancelBinding);
            Panel.Click("Reset Controls", RestoreControls);
            Panel.Click("Touch Reset", RestoreControls);
            Panel.Click("Touch Back", () => Panel.Show("Touch Page", false));

            Slide("Master", (data, value) => data.master = value, true);
            Slide("Music", (data, value) => data.music = value, true);
            Slide("Effects", (data, value) => data.effects = value, true);
            Slide("Sharpness", (data, value) => data.renderScale = value, true);
            Slide("Touch Size", (data, value) => data.touchScale = value, false);
            Slide("Touch Clarity", (data, value) => data.touchOpacity = value, false);
            Slide("Touch Deadzone", (data, value) => data.deadzone = value, false);
            Choose("Preset", 3, (data, i) => data.SetPreset(i), true);
            Choose("Rate", 3, (data, i) => data.fps = Rates[i], true);
            Choose("Smoothing", 3, (data, i) => data.msaa = Samples[i], true);
            Choose("Mode", 3, (data, i) => data.displayMode = i, true);
            Choose("Size", 3, (data, i) =>
            {
                data.windowWidth = windowSizes[i].x;
                data.windowHeight = windowSizes[i].y;
                data.displayMode = (int)DisplayMode.Windowed;
            }, true);
            Toggle("Shadows", data => data.shadows = !data.shadows, true);
            Toggle("VSync", data => data.vsync = !data.vsync, true);
            Toggle("Left Handed", data => data.leftHanded = !data.leftHanded, false);

            Panel.Press("Scheme 1").GetComponentInChildren<TMP_Text>(true).text = GameControls.SchemeName(ControlScheme.Keyboard);
            Panel.Press("Scheme 2").GetComponentInChildren<TMP_Text>(true).text = GameControls.SchemeName(ControlScheme.Mouse);
            Panel.Click("Scheme 1", () => SetControlScheme((int)ControlScheme.Keyboard));
            Panel.Click("Scheme 2", () => SetControlScheme((int)ControlScheme.Mouse));
            Panel.Click("Scheme 3", () => Panel.Show("Touch Page", true));
            // Phones and tablets play with touch; the hitting choice only applies with a mouse.
            Panel.Show("Scheme 1", !Application.isMobilePlatform);
            Panel.Show("Scheme 2", !Application.isMobilePlatform);
            foreach (var action in Keys)
            {
                var row = keyRows.Add("Key " + action);
                int index = (int)action;
                row.Text("Action", GameSettings.ActionName(action));
                row.Click("Key", () => BeginBinding(index)).interactable = action != GameAction.Settings;
            }
            for (int i = 0; i < 3; i++)
            {
                Panel.Show("Size " + (i + 1), i < windowSizes.Length);
                if (i < windowSizes.Length)
                    Panel.Press("Size " + (i + 1)).GetComponentInChildren<TMP_Text>(true).text = WindowSizes.Label(windowSizes[i]);
            }
            if (!DesktopWindow.Supported)
                Panel.Text("Window Note", "Trong Unity Editor, lựa chọn chỉ được lưu, cửa sổ không đổi.");
        }
        void Slide(string key, Action<SettingsData, float> write, bool preview) =>
            Panel.Get<Slider>(key).onValueChanged.AddListener(value =>
            {
                if (refreshing)
                    return;
                write(Draft, value);
                Changed(preview);
            });
        void Choose(string key, int count, Action<SettingsData, int> write, bool preview)
        {
            for (int i = 0; i < count; i++)
            {
                int choice = i;
                Panel.Click($"{key} {i + 1}", () =>
                {
                    write(Draft, choice);
                    Changed(preview);
                });
            }
        }
        void Toggle(string key, Action<SettingsData> flip, bool preview) =>
            Panel.Click(key, () =>
            {
                flip(Draft);
                Changed(preview);
            });
        /// <summary>The first page depends on where the settings were opened: in the lobby or over a running match.</summary>
        void ShowHost()
        {
            var host = SettingsOverlay.Host;
            bool game = host?.IsGameplay ?? false, signOut = host?.CanSignOut ?? false;
            Panel.Show("Resume Row", game);
            Panel.Show("Leave Row", game);
            Panel.Show("Account Row", signOut);
            Panel.Show("Quit Row", GameExit.Supported);
            Panel.Text("Account Title", host is ISettingsAccount account && !string.IsNullOrEmpty(account.PlayerName) ? account.PlayerName : "Tài khoản");
            Panel.Text("Context", game ? "Trận đang tạm dừng" : "");
        }
        void Start()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(Panel.Press("Tab 1").gameObject);
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            // The quit confirmation above Settings owns Esc while it is open.
            if (keyboard == null || GameExit.PromptOpen)
                return;
            if (Capturing)
            {
                if (Time.frameCount <= captureFrame + 1)
                    return;
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    CancelBinding();
                    return;
                }
                var key = keyboard.allKeys.FirstOrDefault(k => k.wasPressedThisFrame);
                if (key != null)
                    TryAssignKey(key.keyCode);
                return;
            }
            if (!keyboard.escapeKey.wasPressedThisFrame)
                return;
            if (Confirming)
                CancelConfirm();
            else if (Panel.Find("Touch Page").gameObject.activeSelf)
                Panel.Show("Touch Page", false);
            else RequestClose();
        }

        /// <summary>Show the tab.</summary>
        public void ShowTab(int tab)
        {
            if (operation || Capturing)
                return;
            for (int i = 0; i < TabCount; i++)
            {
                Panel.Show("Page " + (i + 1), i == tab);
                var button = Panel.Press("Tab " + (i + 1)).transform;
                button.GetComponentInChildren<PaddleButton>(true).chosen = i == tab;
                button.Find("Tape").gameObject.SetActive(i != tab);
                button.Find("Tape On").gameObject.SetActive(i == tab);
            }
        }
        /// <summary>Choose how the player hits: the shot keys or the mouse.</summary>
        public void SetControlScheme(int scheme)
        {
            Draft.controlScheme = scheme == (int)ControlScheme.Mouse ? (int)ControlScheme.Mouse : (int)ControlScheme.Keyboard;
            Changed(false);
        }
        /// <summary>Show the appropriate quit confirmation for the lobby or active game.</summary>
        public void QuitGame()
        {
            bool game = SettingsOverlay.Host?.IsGameplay ?? false;
            Confirm("Thoát PickleVerse?", (game ? "Bạn sẽ rời trận đang chơi. " : "") + (Dirty ? "Các thay đổi chưa áp dụng sẽ không được lưu." : "Tiến trình của bạn đã được lưu."), "THOÁT GAME", GameExit.Quit);
        }
        void Changed(bool preview)
        {
            Dirty = true;
            if (preview)
                SettingsRuntime.Apply(Draft);
            Panel.Text("Status", "Chưa lưu thay đổi");
            Refresh();
        }

        /// <summary>Begin the binding.</summary>
        public void BeginBinding(int action)
        {
            if (action == (int)GameAction.Settings || operation)
                return;
            bindingAction = action;
            captureFrame = Time.frameCount;
            Panel.Text("Capture Title", "Nhấn phím mới");
            Panel.Text("Capture Message", GameSettings.ActionName((GameAction)action) + " đang dùng phím " + GameSettings.KeyName((Key)Draft.keys[action]) + ".\nEsc để hủy.");
            Panel.Show("Capture", true);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
        }
        /// <summary>Attempt to assign the key and report whether it succeeds.</summary>
        public bool TryAssignKey(Key key)
        {
            if (bindingAction < 0)
                return false;
            if (!GameSettings.TryBind(Draft, (GameAction)bindingAction, key, out var error))
            {
                Panel.Text("Capture Message", error + "\nChọn phím khác, hoặc Esc để hủy.");
                return false;
            }
            CancelBinding();
            Changed(false);
            return true;
        }
        /// <summary>Cancel the binding.</summary>
        public void CancelBinding()
        {
            bindingAction = -1;
            Panel.Show("Capture", false);
        }
        /// <summary>Move the touch.</summary>
        public void MoveTouch(int index, Vector2 position)
        {
            if (Draft.leftHanded)
                position.x = 1 - position.x;
            Draft.touchPositions[index] = new Vector2(Mathf.Clamp(position.x, .05f, .95f), Mathf.Clamp(position.y, .06f, .78f));
            Changed(false);
        }
        /// <summary>Apply the settings screen and refresh the displayed state.</summary>
        public void Apply()
        {
            CancelBinding();
            GameSettings.Commit(Draft);
            baseline = GameSettings.Current.Copy();
            Draft = baseline.Copy();
            Dirty = false;
            Panel.Text("Status", "Đã áp dụng và lưu");
            Refresh();
        }
        /// <summary>Restore the defaults.</summary>
        public void RestoreDefaults()
        {
            Confirm("Khôi phục mặc định?", "Mọi cài đặt trở về như lúc mới cài game. Bạn vẫn xem lại được trước khi áp dụng.", "KHÔI PHỤC", () =>
            {
                Draft = SettingsData.Defaults();
                Changed(true);
            });
        }
        /// <summary>Restore the controls.</summary>
        public void RestoreControls()
        {
            var d = SettingsData.Defaults();
            Draft.keys = d.keys;
            Draft.touchPositions = d.touchPositions;
            Draft.touchScale = d.touchScale;
            Draft.touchOpacity = d.touchOpacity;
            Draft.deadzone = d.deadzone;
            Draft.sprintThreshold = d.sprintThreshold;
            Draft.leftHanded = false;
            Draft.controlScheme = d.controlScheme;
            Changed(false);
        }
        /// <summary>Go back to the saved settings.</summary>
        public void Discard()
        {
            Draft = baseline.Copy();
            SettingsRuntime.Apply(baseline);
            Dirty = false;
            Panel.Text("Status", "");
            Refresh();
        }
        /// <summary>Request the close.</summary>
        public void RequestClose()
        {
            if (operation)
                return;
            if (Dirty)
                Confirm("Bỏ các thay đổi?", "Bạn đã đổi cài đặt nhưng chưa áp dụng.", "BỎ VÀ ĐÓNG", () =>
                {
                    Discard();
                    SettingsOverlay.Close();
                });
            else SettingsOverlay.Close();
        }
        /// <summary>Resume the settings screen.</summary>
        public void Resume()
        {
            if (Dirty)
                Confirm("Áp dụng rồi chơi tiếp?", "Các thay đổi sẽ được lưu trước khi quay lại trận.", "ÁP DỤNG", () =>
                {
                    Apply();
                    SettingsOverlay.Close(true);
                });
            else SettingsOverlay.Close(true);
        }
        /// <summary>Leave the match.</summary>
        public void LeaveMatch()
        {
            var message = SettingsOverlay.Host is ISettingsLeaveConfirmation context ? context.LeaveConfirmation : "Trận đang chơi sẽ kết thúc và bạn trở về đại sảnh.";
            Confirm("Rời trận?", message, "RỜI TRẬN", () =>
            {
                Discard();
                SettingsOverlay.Host?.LeaveToMenu();
            });
        }
        /// <summary>Sign out of the active account through the current scene's session flow.</summary>
        public void SignOut()
        {
            Confirm("Đăng xuất?", "Bạn sẽ trở về màn hình đăng nhập.", "ĐĂNG XUẤT", SignOutConfirmed);
        }
        async void SignOutConfirmed()
        {
            operation = true;
            Panel.Text("Status", "Đang đăng xuất…");
            try
            {
                await (SettingsOverlay.Host?.SignOutAsync() ?? System.Threading.Tasks.Task.CompletedTask);
                if (this) Panel.Text("Status", "Đã đăng xuất.");
            }
            catch (Exception error)
            {
                if (this) Panel.Text("Status", error.Message);
            }
            finally
            {
                operation = false;
            }
        }
        void Confirm(string question, string message, string yes, Action action)
        {
            CancelBinding();
            confirmed = action;
            Panel.Text("Confirm Title", question);
            Panel.Text("Confirm Message", message);
            Panel.Press("Confirm Yes").GetComponentInChildren<TMP_Text>(true).text = yes;
            Panel.Show("Confirm", true);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(Panel.Press("Confirm No").gameObject);
        }
        /// <summary>Accept the confirm.</summary>
        public void AcceptConfirm()
        {
            var action = confirmed;
            confirmed = null;
            Panel.Show("Confirm", false);
            action?.Invoke();
        }
        /// <summary>Cancel the confirm.</summary>
        public void CancelConfirm()
        {
            confirmed = null;
            Panel.Show("Confirm", false);
        }

        /// <summary>Write every value of the draft onto the panel.</summary>
        void Refresh()
        {
            refreshing = true;
            foreach (var (key, value) in new[] { ("Master", Draft.master), ("Music", Draft.music), ("Effects", Draft.effects), ("Sharpness", Draft.renderScale),
                         ("Touch Size", Draft.touchScale), ("Touch Clarity", Draft.touchOpacity), ("Touch Deadzone", Draft.deadzone) })
            {
                Panel.Get<Slider>(key).SetValueWithoutNotify(value);
                Panel.Text(key + " Value", $"{value * 100:0}%");
            }
            Switch("Shadows", Draft.shadows);
            Switch("VSync", Draft.vsync);
            Switch("Left Handed", Draft.leftHanded);
            Mark("Preset", i => i == Draft.graphics);
            Mark("Rate", i => Rates[i] == Draft.fps);
            Mark("Smoothing", i => Samples[i] == Draft.msaa);
            Mark("Mode", i => i == Draft.displayMode);
            var monitor = DesktopWindow.MonitorSize;
            var size = WindowSizes.Resolve(Draft.windowWidth, Draft.windowHeight, monitor.x, monitor.y);
            Mark("Size", i => Draft.Display == DisplayMode.Windowed && i < windowSizes.Length && windowSizes[i] == size);
            Mark("Scheme", i => i == Draft.controlScheme);
            for (int i = 0; i < Keys.Length; i++)
                keyRows[i].Press("Key").GetComponentInChildren<TMP_Text>(true).text = GameSettings.KeyName((Key)Draft.keys[(int)Keys[i]]);
            string drive = GameSettings.KeyName(Draft.KeyFor(GameAction.Drive)), dink = GameSettings.KeyName(Draft.KeyFor(GameAction.Dink)), volley = GameSettings.KeyName(Draft.KeyFor(GameAction.Volley));
            Panel.Text("Combo Hint", GameControls.MouseAimFor(Draft, Application.isMobilePlatform)
                ? "Chuột trái đánh mạnh, chuột phải đánh mềm, giữ để nạp lực."
                : $"Bấm vào một phím để đổi. Bỏ nhỏ: {drive} + {dink}. Đập bóng: {drive} + {volley}.");
            foreach (var handle in handles)
                handle.Refresh();
            Panel.Press("Apply").interactable = Panel.Press("Undo").interactable = Dirty;
            refreshing = false;
        }
        void Mark(string key, Func<int, bool> chosen)
        {
            for (int i = 0; i < 3; i++)
                ScreenUiTheme.Selection(Panel.Press($"{key} {i + 1}"), chosen(i));
        }
        void Switch(string key, bool on)
        {
            var button = Panel.Press(key).transform;
            button.Find("Ball On").gameObject.SetActive(on);
            button.Find("Ball Off").gameObject.SetActive(!on);
        }
        void OnDestroy()
        {
            if (Dirty)
                SettingsRuntime.Apply(baseline);
            SettingsOverlay.NotifyDestroyed();
        }
    }
}
