// Mục đích tệp: thông báo cho người chơi khi mức đồ họa đang chọn làm game bị giật.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>Finds lag that lasts, from the real frame times. One long frame is not lag.</summary>
    public sealed class FrameRateWatch
    {
        public const float WindowSeconds = 4, LagRatio = .8f;
        const int LagWindows = 2;
        float time;
        int frames, slowWindows;
        /// <summary>Average of the last complete window.</summary>
        public float FrameRate { get; private set; }
        /// <summary>Start measuring again.</summary>
        public void Reset()
        {
            time = 0;
            frames = slowWindows = 0;
        }
        /// <summary>
        /// Add a frame. Returns true when <see cref="LagWindows"/> windows in a row stayed clearly below the smooth rate:
        /// 60 FPS, or the player's own limit when it is lower.
        /// </summary>
        public bool Step(float dt, int limit)
        {
            // Loading, or a window being dragged.
            if (dt <= 0 || dt > 1)
                return false;
            time += dt;
            frames++;
            if (time < WindowSeconds)
                return false;
            FrameRate = frames / time;
            time = 0;
            frames = 0;
            slowWindows = FrameRate < Mathf.Min(60, limit) * LagRatio ? slowWindows + 1 : 0;
            if (slowWindows < LagWindows)
                return false;
            slowWindows = 0;
            return true;
        }
    }

    /// <summary>
    /// The game keeps the graphics the player chose, so a PC that is too slow for them lags. This panel, authored in
    /// Prefabs/UI and placed in the court scenes and the lobby, then names the level to change to. It takes no input,
    /// shows once, and again only after the settings changed.
    /// </summary>
    public sealed class GraphicsNotice : MonoBehaviour
    {
        public RectTransform panel;
        public CanvasGroup opacity;
        public TMP_Text title, detail;
        [Tooltip("How the graphics settings are reached from this scene.")]
        public string way = "nhấn Esc, mở thẻ Đồ họa";
        // The first seconds of a scene still load and compile, which is not the fault of the graphics level.
        public float settleSeconds = 5, visibleSeconds = 10, fadeSeconds = .25f;
        readonly FrameRateWatch watch = new FrameRateWatch();
        float settle, age;
        bool told;
        public bool Visible => panel && panel.gameObject.activeSelf;

        /// <summary>Wait for lag and follow changes of the settings.</summary>
        void OnEnable()
        {
            Rearm();
            GameSettings.Changed += Rearm;
        }
        /// <summary>Stop following the settings.</summary>
        void OnDisable()
        {
            GameSettings.Changed -= Rearm;
        }
        /// <summary>Hide the notice and allow it once more.</summary>
        void Rearm()
        {
            told = false;
            Wait();
        }
        /// <summary>Hide the notice and measure again after the scene settles.</summary>
        void Wait()
        {
            settle = settleSeconds;
            watch.Reset();
            if (panel)
                panel.gameObject.SetActive(false);
        }
        /// <summary>Measure the frames of the scene, or fade the notice while it shows.</summary>
        void Update()
        {
            // Phones lower the render scale on their own (see MatchRenderBudget).
            if (MobileRenderPolicy.Enabled)
                return;
            if (SettingsOverlay.IsOpen || SettingsOverlay.Loading || SceneLoading.IsBlocking || !Application.isFocused)
            {
                Wait();
                return;
            }
            Step(Time.unscaledDeltaTime);
        }
        /// <summary>Advance the notice by one frame.</summary>
        public void Step(float dt)
        {
            if (Visible)
            {
                age += Mathf.Min(dt, .1f);
                opacity.alpha = Mathf.Clamp01(Mathf.Min(age, visibleSeconds - age) / fadeSeconds);
                if (age >= visibleSeconds)
                    panel.gameObject.SetActive(false);
                return;
            }
            if (told)
                return;
            if (settle > 0)
            {
                settle -= dt;
                return;
            }
            var settings = GameSettings.Current;
            if (!watch.Step(dt, settings.fps))
                return;
            string advice = Advice(settings);
            if (advice == null)
                return;
            told = true;
            age = 0;
            title.text = "GAME ĐANG GIẬT LAG";
            detail.text = Message(way, advice, watch.FrameRate);
            opacity.alpha = 0;
            panel.gameObject.SetActive(true);
        }
        /// <summary>
        /// What the notice says: the player's own wording first, then how to get there from this scene and the next lighter
        /// choice, with the frame rate measured.
        /// </summary>
        public static string Message(string way, string advice, float frameRate) =>
            "Hiện tại có tình trạng giật lag, hãy vào cài đặt giảm mức đồ họa xuống để có trải nghiệm mượt hơn.\n" +
            $"Khoảng {frameRate:0} khung hình/giây. Gợi ý: {way}, rồi {advice}.";
        /// <summary>The next change that makes the game lighter, or null when the settings are already the lightest.</summary>
        public static string Advice(SettingsData settings) =>
            settings.graphics == 2 ? "chọn mức Cân bằng" :
            settings.graphics == 1 ? "chọn mức Thấp" :
            settings.renderScale > SettingsData.LowRenderScale + .001f ? "giảm Độ nét hình ảnh" :
            settings.shadows ? "tắt Bóng đổ" :
            settings.msaa > 1 ? "tắt Khử răng cưa" : null;
    }
}
