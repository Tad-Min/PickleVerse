// Mục đích tệp: bộ đọc nhấn – giữ – thả chuột cho điều khiển đánh bóng bằng chuột.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Chuột trái là họ cú mạnh, chuột phải là họ cú mềm.
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>A completed press: the button family, its charge (0–1) and how far it was held past full charge (0–1).</summary>
    public struct MouseShotRelease
    {
        public ShotFamily family;
        public float charge, overhold, held;
    }

    /// <summary>
    /// Pure press–hold–release state machine. A shot is committed once, when the held button is released. Pressing
    /// the other button while holding cancels. A cancelled or blocked press must be released before a new one starts,
    /// the same rule as <see cref="ShotInput"/>.
    /// </summary>
    public sealed class MouseShotInput
    {
        public const float TapTime = .08f, FullTime = .60f, OverholdGrace = .40f, OverholdSpan = .80f;
        bool locked;
        public ShotFamily Charging { get; private set; }
        public double PressedAt { get; private set; }
        public string Feedback { get; private set; } = "";

        /// <summary>Charge (0–1) for a press held for <paramref name="held"/> seconds: a tap is 0, full after <see cref="FullTime"/>.</summary>
        public static float ChargeFor(float held) => Mathf.Clamp01((held - TapTime) / (FullTime - TapTime));
        /// <summary>Accuracy penalty (0–1) for holding a full charge longer than the grace period.</summary>
        public static float OverholdFor(float held) => Mathf.Clamp01((held - FullTime - OverholdGrace) / OverholdSpan);
        /// <summary>Charge of the current press at <paramref name="now"/>, or 0 when no press is charging.</summary>
        public float Charge(double now) => Charging == ShotFamily.None ? 0 : ChargeFor((float)(now - PressedAt));
        /// <summary>Overhold of the current press at <paramref name="now"/>.</summary>
        public float Overhold(double now) => Charging == ShotFamily.None ? 0 : OverholdFor((float)(now - PressedAt));

        /// <summary>Drop the current press. Buttons still held stay ignored until they are released.</summary>
        public void Cancel()
        {
            Charging = ShotFamily.None;
            locked = true;
        }

        /// <summary>Advance with the current button states; returns true once, when a charging button is released.</summary>
        public bool Tick(bool hard, bool soft, bool cancel, double now, out MouseShotRelease release, bool blocked = false)
        {
            release = default;
            if (cancel || blocked)
            {
                if (cancel && Charging != ShotFamily.None)
                    Feedback = "Đã hủy cú đánh";
                Cancel();
            }
            if (!hard && !soft)
            {
                bool released = Charging != ShotFamily.None && !locked;
                if (released)
                {
                    float held = Mathf.Max(0, (float)(now - PressedAt));
                    release = new MouseShotRelease { family = Charging, held = held, charge = ChargeFor(held), overhold = OverholdFor(held) };
                    Feedback = "";
                }
                Charging = ShotFamily.None;
                locked = false;
                return released;
            }
            if (locked)
                return false;
            if (Charging == ShotFamily.None)
            {
                // Both buttons in the same frame is ambiguous: wait for a clean press.
                if (hard && soft)
                {
                    Cancel();
                    return false;
                }
                Charging = hard ? ShotFamily.Hard : ShotFamily.Soft;
                PressedAt = now;
                return false;
            }
            bool other = Charging == ShotFamily.Hard ? soft : hard;
            if (other)
            {
                Feedback = "Đã hủy cú đánh";
                Cancel();
            }
            return false;
        }
    }
}
