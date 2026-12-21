// Mục đích tệp: nhịp của màn xác nhận trận, khớp từng hình với phim nền dựng ở BlenderWork/ready_check.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Toán thuần, kiểm thử được, không cấp phát.
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// When each piece of the ready check moves, in seconds of the intro film (30 frames a second). The film itself carries
    /// the lamp cuts, the hit on the net tape and the cinema bars; the interface lands as the bars open.
    /// </summary>
    public static class ReadyCheckTimeline
    {
        public const float Fps = 30;
        /// <summary>The trailer cut: 104 frames, then the film runs on into three rounds of the 4 s waiting loop.</summary>
        public const float Intro = 104 / Fps, Loop = 4, FilmSeconds = Intro + 3 * Loop;
        public const float Title = Intro - .66f, Mine = Intro - .52f, Theirs = Intro - .45f, Clock = Intro - .30f, Buttons = Intro - .20f;
        /// <summary>Second card of a side in doubles.</summary>
        public const float Pair = .06f;
        public const float TitleSlam = .20f, CardSlide = .24f, Rise = .26f, Flip = .26f, Pop = .24f;
        /// <summary>From the moment everyone accepted: the interface leaves, VÀO SÂN! lands, a white flash, then dark.</summary>
        public const float Leave = .28f, GoAt = .27f, GoSlam = .22f, FlashAt = 1.05f, Finale = 1.3f, Dark = 1.6f;
        /// <summary>Distances in the 1920 x 1080 drawing.</summary>
        public const float CardFrom = 760, CardLeave = 900, TitleLeave = 260, BottomFrom = 420, BottomLeave = 520;

        public static float Clamp01(float t) => Mathf.Clamp01(t);
        /// <summary>Ease with a little overshoot, as the court kit's pieces land.</summary>
        public static float Back(float t, float s = 1.25f) { t = Mathf.Clamp01(t) - 1; return 1 + (s + 1) * t * t * t + s * t * t; }
        public static float In(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        /// <summary>The title slams down from 1.45 times its size.</summary>
        public static float TitleScale(float t) => t <= Title ? 1.45f : 1.45f - .45f * Back((t - Title) / TitleSlam, 1.7f);
        public static float TitleAlpha(float t) => Clamp01((t - Title) / TitleSlam * 3);
        /// <summary>How far a card still is from its place: 1 off screen, 0 at rest (it overshoots a little).</summary>
        public static float CardAway(float t, float t0) => 1 - Back((t - t0) / CardSlide, 1.6f);
        public static float RiseAway(float t, float t0) => 1 - Back((t - t0) / Rise);
        /// <summary>The interface leaving once everyone accepted: 0 still, 1 gone.</summary>
        public static float Leaving(float t, float allReady) => allReady < 0 || t < allReady ? 0 : In((t - allReady) / Leave);

        /// <summary>A card turning over: width 1 -> 0 (the face changes) -> 1.</summary>
        public static float FlipWidth(float t, float t0)
        {
            float u = (t - t0) / Flip;
            return u <= 0 || u >= 1 ? 1 : Mathf.Abs(Mathf.Cos(u * Mathf.PI));
        }
        public static bool Flipped(float t, float t0) => t - t0 >= Flip * .5f;
        /// <summary>After turning over the card swells once.</summary>
        public static float FlipPop(float t, float t0)
        {
            float u = (t - t0 - Flip) / Pop;
            return u > 0 && u < 1 ? 1 + .055f * Mathf.Sin(Mathf.PI * u) * (1 - u) : 1;
        }
        /// <summary>A digit of the flip clock turning: 1 -> 0 -> 1 in 0.14 s.</summary>
        public static float DigitHeight(float sinceChange) => sinceChange >= .14f ? 1 : Mathf.Abs(Mathf.Cos(sinceChange / .14f * Mathf.PI));

        /// <summary>VÀO SÂN! lands big and settles; it fades with the flash.</summary>
        public static float GoScale(float t, float allReady) => 1.55f - .55f * Back((t - allReady - GoAt) / GoSlam, 2.2f);
        public static float GoAlpha(float t, float allReady) => Clamp01((t - allReady - GoAt) / GoSlam * 2.5f) * (1 - Clamp01((t - allReady - FlashAt - .1f) / .2f));
        /// <summary>White flash, then the screen goes dark until the court loads.</summary>
        public static float FlashWhite(float t, float allReady) { float d = t - allReady - FlashAt; return Clamp01(d / .12f) * (1 - Clamp01((d - .2f) / .3f)); }
        public static float FlashDark(float t, float allReady) => Clamp01((t - allReady - FlashAt - .2f) / .35f);

        /// <summary>Shake of the interface when a piece lands, in pixels of the drawing (the film shakes on its own).</summary>
        public static Vector2 Shake(float t, float offset)
        {
            float x = 0, y = 0;
            Add(Title + .17f, 13, 10); Add(Mine + .22f, 7, 12); Add(Theirs + .22f, 7, 12);
            return new Vector2(x, y);
            void Add(float at, float amp, float decay)
            {
                at += offset;
                if (t < at) return;
                float a = amp * Mathf.Exp(-(t - at) * decay);
                x += a * Mathf.Sin(t * 91 + at * 13);
                y += a * Mathf.Cos(t * 77 + at * 7);
            }
        }
    }
}
