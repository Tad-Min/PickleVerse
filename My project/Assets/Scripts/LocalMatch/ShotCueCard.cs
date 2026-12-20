// Mục đích tệp: thẻ chỉ dẫn phím dưới chân sân của học viện và hướng dẫn cơ bản.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>Which key to press, what to do with it and how long is left. The pieces are "Keys", "Cue Title", "Cue Note" and "Cue Bar".</summary>
    public readonly struct ShotCueCard
    {
        readonly UiParts parts;
        public ShotCueCard(UiParts parts) => this.parts = parts;

        public void Show(string keys, string title, string note, float bar = -1)
        {
            parts.Show("Keys Cap", keys.Length > 0);
            Write("Keys", keys);
            Write("Cue Title", title);
            Write("Cue Note", note);
            parts.Show("Cue Bar Groove", bar >= 0);
            if (bar >= 0)
                parts.Fill("Cue Bar", bar);
        }
        void Write(string piece, string text)
        {
            var label = parts.Label(piece);
            if (label.text != text)
                label.text = text;
        }

        /// <summary>The key cap of a drill: shot keys, a mouse button, or the swipe of a touch button.</summary>
        public static string Keys(ShotIntent shot, int mask, bool mouse, bool touch)
        {
            if (touch)
                return TouchShotGesture.Hint(mask);
            if (!mouse)
                return GameControls.ShotKeys(mask);
            var family = MouseDrill.Family(shot.kind);
            return family == ShotFamily.None ? "CHUỘT" : MouseAimControl.ButtonName(family);
        }
        /// <summary>What a mouse drill asks for besides its button.</summary>
        public static string MouseGoal(int mask) =>
            (MouseDrill.NeedsCross(mask) ? "Ngắm chéo sân" : "Ngắm vòng đích") + (MouseDrill.NeedsPower(mask) ? ", lực từ " + Mathf.RoundToInt(ShotClassifier.PowerCharge * 100) + "%" : "");
    }
}
