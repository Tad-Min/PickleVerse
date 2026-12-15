// Mục đích tệp: thành phần trận đấu Render ngân sách.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Render budget of the court. On PC the 3D view keeps the sharpness the player chose for the whole match; a PC that
    /// cannot hold it is told so by <see cref="GraphicsNotice"/>. Phones scale the 3D view to the 60 FPS budget, without
    /// scaling Overlay HUDs or the simulation.
    /// </summary>
    [DefaultExecutionOrder(-250)]
    public sealed class MatchRenderBudget : MonoBehaviour
    {
        // Zero preserves the match budget. Guided practice can prefer a higher
        // presentation rate without changing the user's saved graphics settings.
        public int preferredFrameRate;
        /// <summary>Configure the practice.</summary>
        public static void ConfigurePractice(GameObject host)
        {
            var budget = host.GetComponent<MatchRenderBudget>();
            if (!budget)
                budget = host.AddComponent<MatchRenderBudget>();
            budget.preferredFrameRate = 120;
        }
        public float Scale { get; private set; }
        public float FrameP95 { get; private set; }
        readonly float[] samples = new float[90], sorted = new float[90];
        int count, index, fastChecks;
        double nextCheck;
        Camera renderCamera;
        /// <summary>Display the scale.</summary>
        float DisplayScale()
        {
            if (!renderCamera)
                renderCamera = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
            int width = renderCamera ? renderCamera.pixelWidth : Screen.width, height = renderCamera ? renderCamera.pixelHeight : Screen.height;
            return MobileRenderPolicy.ScaleCeiling(width, height);
        }
        /// <summary>Activate the match render budget when Unity enables the component and update the count.</summary>
        void OnEnable()
        {
            count = index = fastChecks = 0;
            Scale = MobileRenderPolicy.Enabled ? Mathf.Min(DisplayScale(), GameSettings.Current.renderScale) : SettingsData.MaximumRenderScale;
            nextCheck = Time.realtimeSinceStartupAsDouble + 1;
            SettingsRuntime.SetPresentationScale(this, Scale, 2);
        }
        /// <summary>Update the match render budget once per rendered frame and update the count.</summary>
        void Update()
        {
            // Lowering the scale here blurred the court, and the settings opened over it, against the player's choice.
            if (!MobileRenderPolicy.Enabled)
                return;
            samples[index] = Time.unscaledDeltaTime * 1000;
            index = (index + 1) % samples.Length;
            count = Mathf.Min(count + 1, samples.Length);
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextCheck || count < 30)
                return;
            nextCheck = now + .75;
            Array.Copy(samples, sorted, count);
            Array.Sort(sorted, 0, count);
            FrameP95 = sorted[Mathf.Min(count - 1, (int)(count * .95f))];
            float display = DisplayScale(), maximum = Mathf.Min(display, GameSettings.Current.renderScale), minimum = Mathf.Min(.7f * display, maximum);
            float next = Mathf.Clamp(Scale, minimum, maximum);
            // A user-selected 30 FPS cap is intentional. Keep headroom below 16.67 ms otherwise.
            int frameRate = MobileRenderPolicy.FrameRate(GameSettings.Current.fps);
            float slow = frameRate <= 60 ? 1000f / frameRate + 1.5f : 14.5f;
            float fast = frameRate == 30 ? 30 : 10.5f;
            if (preferredFrameRate > 0)
            {
                int target = Mathf.Max(30, Mathf.Min(frameRate, preferredFrameRate));
                slow = 1000f / target + 1.2f;
                fast = 1000f / target * .82f;
            }
            if (FrameP95 > slow)
            {
                next = Mathf.Max(minimum, next - .075f);
                fastChecks = 0;
            }
            else if (FrameP95 < fast)
            {
                if (++fastChecks >= 3)
                {
                    next = Mathf.Min(maximum, next + .025f);
                    fastChecks = 0;
                }
            }
            else fastChecks = 0;
            if (Mathf.Abs(next - Scale) < .001f)
                return;
            Scale = next;
            SettingsRuntime.SetPresentationScale(this, Scale, 2);
        }
        /// <summary>Deactivate the match render budget when Unity disables the component.</summary>
        void OnDisable()
        {
            SettingsRuntime.ReleasePresentationScale(this);
        }
    }
}
