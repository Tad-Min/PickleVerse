// Mục đích tệp: thành phần sảnh Render ngân sách.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Scales the lobby's 3D view of a phone to its frame budget; Overlay UI stays at display resolution. On PC the lobby keeps
    /// the sharpness the player chose, as the court does (see <see cref="MatchRenderBudget"/>).
    /// </summary>
    public sealed class LobbyRenderBudget : MonoBehaviour
    {
        public float Scale { get; private set; }
        readonly float[] samples = new float[120], sorted = new float[120];
        int count, index;
        double nextCheck;
        /// <summary>Activate the lobby render budget when Unity enables the component and update the count.</summary>
        void OnEnable()
        {
            count = index = 0;
            Scale = MobileRenderPolicy.Enabled ? Mathf.Min(MobileRenderPolicy.ScaleCeiling(Screen.width, Screen.height), GameSettings.Current.renderScale)
                : SettingsData.MaximumRenderScale;
            nextCheck = Time.realtimeSinceStartupAsDouble + 1;
            SettingsRuntime.SetPresentationScale(this, Scale);
        }
        /// <summary>Update the lobby render budget once per rendered frame and update the count.</summary>
        void Update()
        {
            // A PC used to start at 75 % here and only ever went down: at 60 FPS no frame is short enough to come back up.
            if (!MobileRenderPolicy.Enabled)
                return;
            samples[index] = Time.unscaledDeltaTime * 1000;
            index = (index + 1) % samples.Length;
            count = Mathf.Min(count + 1, samples.Length);
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextCheck || count < 30)
                return;
            nextCheck = now + 1;
            Array.Copy(samples, sorted, count);
            Array.Sort(sorted, 0, count);
            float p95 = sorted[Mathf.Min(count - 1, (int)(count * .95f))];
            float display = MobileRenderPolicy.ScaleCeiling(Screen.width, Screen.height);
            float maximum = Mathf.Min(display, GameSettings.Current.renderScale), minimum = Mathf.Min(.7f * display, maximum);
            float next = Mathf.Clamp(Scale, minimum, maximum);
            int frameRate = MobileRenderPolicy.FrameRate(GameSettings.Current.fps);
            float slow = frameRate > 0 && frameRate <= 60 ? 1000f / frameRate + 1.5f : 16;
            if (p95 > slow)
                next = Mathf.Max(minimum, next - .05f);
            else if (p95 < 10.5f)
                next = Mathf.Min(maximum, next + .025f);
            if (Mathf.Abs(next - Scale) < .001f)
                return;
            Scale = next;
            SettingsRuntime.SetPresentationScale(this, Scale);
        }
        /// <summary>Deactivate the lobby render budget when Unity disables the component.</summary>
        void OnDisable()
        {
            SettingsRuntime.ReleasePresentationScale(this);
        }
    }
}
