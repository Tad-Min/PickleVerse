// Mục đích tệp: thành phần Sfx Library.
// Nhóm chức năng: phát nhạc, hiệu ứng âm thanh và điều khiển âm lượng. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Audio
{
    public enum GameSfx { HitNormal, Serve, HitStrong, ShoeSkid, Footstep, Countdown, FaultWhistle, GameWhistle }

    public sealed class SfxLibrary : ScriptableObject
    {
        public AudioClip[] clips = new AudioClip[8];
        [Tooltip("The interface: a button pressed, and a piece of a screen coming in.")]
        public AudioClip uiPress, uiCard;
        /// <summary>Return the clip for SFX library.</summary>
        public AudioClip Clip(GameSfx sound) => clips[(int)sound];
    }
}
