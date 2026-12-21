// Mục đích tệp: phim nền, tiếng và chân dung của màn xác nhận trận, gắn sẵn trong Prefabs/UI/Ready Check.prefab.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Dựng từ BlenderWork/ready_check (Sân phố đêm).
using UnityEngine;
using UnityEngine.Video;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// What the ready check plays. The intro film runs on into three rounds of the waiting loop, so it never has to loop
    /// inside the confirmation window; the finale starts when everyone has accepted. The films carry no sound: the
    /// sounds are clips of their own, played with the effects volume.
    /// </summary>
    public sealed class ReadyCheckMedia : MonoBehaviour
    {
        public VideoClip intro, finale;
        public AudioClip introSound, finaleSound;
        public Sprite malePortrait, femalePortrait;
    }
}
