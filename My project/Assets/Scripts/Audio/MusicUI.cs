// Mục đích tệp: màn nghe nhạc ở sảnh và cây vợt mở màn đó.
// Nhóm chức năng: phát nhạc, hiệu ứng âm thanh và điều khiển âm lượng. Giao diện dựng sẵn trong Prefabs/UI/MusicUI/Music Player.prefab; mã ở đây đổ dữ liệu và nhận thao tác.
using System;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.Audio
{
    // Close Esc after front-end controllers have observed the modal input scope.
    [DefaultExecutionOrder(20000)]
    public sealed class MusicUI : MonoBehaviour
    {
        public static event Action<MusicUI> MenuLayoutRequested;
        public Canvas canvas;
        public RectTransform safeArea, mini;
        public Button miniButton;
        public GameObject panel;
        [Tooltip("The ball with headphones; it nods while music plays.")]
        public RectTransform ball;

        const float NodAngle = 4.5f, NodPeriod = 1.9f;
        public bool IsOpen => panel.activeSelf;
        UiParts parts;
        UiRows rows;
        MusicPlayer player;
        GraphicRaycaster raycaster;
        GameObject previousSelection;
        string scene;
        float progressTick, nod;
        int shownSeconds = -1;
        Camera suspendedCamera;
        bool suspendedCameraWasEnabled;
        SettingsData volumeDraft;

        void Awake()
        {
            panel.SetActive(false);
            parts = panel.GetComponentInChildren<UiParts>(true);
            rows = new UiRows(parts.Part("Track Row"));
            raycaster = canvas.GetComponent<GraphicRaycaster>();
            // Front-end text stays at display resolution when the 3D lobby scales.
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            miniButton.onClick.AddListener(Open);
            parts.Click("Close", Close);
            parts.Click("Previous", () => player.Previous());
            parts.Click("Next", () => player.Next());
            parts.Click("Play Pause", () => player.TogglePause());
            parts.Click("Resume", () => player.TogglePause());
            parts.Click("Auto Next", () => player.AutoNext = !player.AutoNext);
            parts.Get<Slider>("Progress").onValueChanged.AddListener(value => player?.Seek(value));
            parts.Get<Slider>("Volume").onValueChanged.AddListener(SetVolume);
            foreach (var button in GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
        }
        /// <summary>Bind the music player.</summary>
        public void Bind(MusicPlayer value)
        {
            player = value;
            player.Changed += Refresh;
            var tracks = player.Library.tracks;
            parts.Text("Count", $"DANH SÁCH  {tracks.Length} BÀI");
            for (int i = 0; i < tracks.Length; i++)
            {
                int index = i;
                var row = rows.Add("Track " + (i + 1));
                row.Text("Name", tracks[i].title);
                row.Text("By", tracks[i].artist);
                row.Text("Length", tracks[i].clip ? TimeText(tracks[i].clip.length) : "");
                var button = row.GetComponent<Button>();
                button.onClick.AddListener(() => player.Select(index));
                UiInteractionVfx.BindNavigation(this, button);
            }
            Refresh();
        }
        /// <summary>Apply the scene.</summary>
        public void ApplyScene(string name)
        {
            if (scene != name)
                Close();
            scene = name;
            mini.gameObject.SetActive(MusicScenePolicy.ShowsWidget(name));
            Visibility();
            if (name == "Menu")
                MenuLayoutRequested?.Invoke(this);
        }
        /// <summary>Open the music page over the lobby.</summary>
        public void Open()
        {
            if (IsOpen)
                return;
            if (player == null || !player.Allowed || !MusicScenePolicy.ShowsWidget(scene) || SettingsOverlay.IsOpen || SettingsOverlay.Loading || !FrontEndModalInput.TryAcquire(this))
                return;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            panel.SetActive(true);
            parts.Get<Slider>("Volume").SetValueWithoutNotify(GameSettings.Current.music);
            progressTick = 1;
            Refresh();
            // The page covers the whole lobby, so the 3D view rests while it is open.
            suspendedCamera = Camera.main;
            if (suspendedCamera)
            {
                suspendedCameraWasEnabled = suspendedCamera.enabled;
                suspendedCamera.enabled = false;
            }
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(parts.Press(player.UserPaused ? "Resume" : "Play Pause").gameObject);
        }
        /// <summary>Close the music page and keep the volume that was chosen on it.</summary>
        public void Close()
        {
            if (panel)
                panel.SetActive(false);
            FrontEndModalInput.Release(this);
            if (volumeDraft != null)
            {
                GameSettings.Commit(volumeDraft);
                volumeDraft = null;
            }
            if (suspendedCamera)
            {
                suspendedCamera.enabled = suspendedCameraWasEnabled;
                suspendedCamera = null;
            }
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            previousSelection = null;
        }
        void SetVolume(float value)
        {
            volumeDraft ??= GameSettings.Current.Copy();
            volumeDraft.music = value;
            SettingsRuntime.PreviewAudio(volumeDraft);
        }
        /// <summary>Refresh the music UI state.</summary>
        void Refresh()
        {
            if (player == null || player.Track == null)
                return;
            var track = player.Track;
            bool playing = !player.UserPaused;
            parts.Text("Title", track.title);
            parts.Text("Artist", track.artist);
            parts.Text("Playing", playing ? "ĐANG PHÁT" : "TẠM DỪNG");
            parts.Text("Duration", TimeText(player.Duration));
            parts.Text("Status", !string.IsNullOrEmpty(player.Error) ? player.Error : player.Loading ? "Đang chuẩn bị bài nhạc…" : "");
            parts.Show("Ball On", player.AutoNext);
            parts.Show("Ball Off", !player.AutoNext);
            // Keyboard focus follows the button that replaced the pressed one.
            string now = playing ? "Play Pause" : "Resume", before = playing ? "Resume" : "Play Pause";
            bool focused = EventSystem.current && EventSystem.current.currentSelectedGameObject == parts.Press(before).gameObject;
            parts.Show(before, false);
            parts.Show(now, true);
            if (focused)
                EventSystem.current.SetSelectedGameObject(parts.Press(now).gameObject);
            for (int i = 0; i < rows.Count; i++)
            {
                bool chosen = i == player.CurrentIndex;
                rows[i].Show("Chosen", chosen);
                rows[i].Show("Pause", chosen && playing);
                rows[i].Show("Play", !(chosen && playing));
                rows[i].Picture("Play").color = chosen ? ScreenUiTheme.Ink : ScreenUiTheme.Text;
                rows[i].Label("Name").color = chosen ? ScreenUiTheme.Ink : ScreenUiTheme.Text;
                rows[i].Label("By").color = rows[i].Label("Length").color = chosen ? ScreenUiTheme.Ink : ScreenUiTheme.Muted;
            }
            shownSeconds = -1;
        }
        void Update()
        {
            if (player == null)
                return;
            Visibility();
            if (!IsOpen)
                return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Close();
                return;
            }
            if (player.Playing && !player.Loading)
                nod += Time.unscaledDeltaTime;
            float swing = Mathf.Sin(nod / NodPeriod * Mathf.PI * 2);
            ball.localRotation = Quaternion.Euler(0, 0, swing * NodAngle);
            progressTick += Time.unscaledDeltaTime;
            if (progressTick < .1f)
                return;
            progressTick = 0;
            int seconds = (int)player.Position;
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                parts.Text("Elapsed", TimeText(player.Position));
            }
            parts.Get<Slider>("Progress").SetValueWithoutNotify(player.Duration > 0 ? player.Position / player.Duration : 0);
        }
        /// <summary>Show the music widget and enable its input only when the current scene and modal state permit it.</summary>
        void Visibility()
        {
            bool visible = player != null && player.Allowed && MusicScenePolicy.ShowsWidget(scene) && !SettingsOverlay.IsOpen && !SettingsOverlay.Loading && (!FrontEndModalInput.IsOpen || FrontEndModalInput.IsOwnedBy(this));
            if (!visible && IsOpen)
                Close();
            if (canvas.enabled != visible)
                canvas.enabled = visible;
            if (raycaster && raycaster.enabled != visible)
                raycaster.enabled = visible;
        }
        static string TimeText(float value)
        {
            int seconds = Mathf.Max(0, (int)value);
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
        void OnDestroy()
        {
            Close();
            if (player != null)
                player.Changed -= Refresh;
        }
    }
}
