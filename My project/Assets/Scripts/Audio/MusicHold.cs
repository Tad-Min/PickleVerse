// Mục đích tệp: tạm dừng nhạc nền trong lúc một âm thanh riêng cần được nghe một mình (màn trình diễn mở đầu của vợt trong Cửa hàng, Bộ sưu tập).
// Nhóm chức năng: âm thanh, nhạc nền và hiệu ứng âm thanh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections.Generic;
using UnityEngine;

namespace PickleVerse.Audio
{
    /// <summary>
    /// Owners that want the background music silent for a while (a skin's reveal and its intro sound). While any owner holds it the music
    /// fades out and pauses where it is; when the last one lets go it resumes from there and fades back in. An owner that is destroyed
    /// lets go by itself. Separate from the listener's own pause and from the scenes without music.
    /// </summary>
    public static class MusicHold
    {
        /// <summary>Seconds the music takes to fade out when held, and back in when released.</summary>
        public const float FadeOut = .3f, FadeIn = .8f;

        static readonly List<Object> holders = new List<Object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => holders.Clear();

        /// <summary>Whether any living owner holds the music.</summary>
        public static bool IsHeld
        {
            get
            {
                for (int i = holders.Count - 1; i >= 0; i--)
                    if (!holders[i])
                        holders.RemoveAt(i);
                return holders.Count > 0;
            }
        }

        /// <summary>Silence the music until this owner releases it (holding twice counts once).</summary>
        public static void Hold(Object owner)
        {
            if (owner && !holders.Contains(owner))
                holders.Add(owner);
        }

        /// <summary>This owner no longer needs silence; the music resumes once no owner is left.</summary>
        public static void Release(Object owner) => holders.Remove(owner);

        /// <summary>The music's gain after dt seconds: towards 0 while held, back to 1 when released.</summary>
        public static float Step(float gain, bool held, float dt) => Mathf.MoveTowards(gain, held ? 0 : 1, dt / (held ? FadeOut : FadeIn));
    }
}
