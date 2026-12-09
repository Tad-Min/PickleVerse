// Mục đích tệp: thành phần nhiều người chơi Types.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;

namespace PickleVerse.Multiplayer
{
    // Shared enums and room/roster DTOs belong to PickleVerse.Entites (RoomModels.cs).

    /// <summary>Uses a monotonic clock. Search starts at 6.000 seconds, never at 5.</summary>
    public sealed class SearchClock
    {
        public const double DelaySeconds = 6, SearchSeconds = 120;
        public bool Running { get; private set; }
        double began;
        /// <summary>Start the now.</summary>
        public void Start(double now, double alreadyElapsed = 0)
        {
            began = now - Math.Max(0, alreadyElapsed);
            Running = true;
        }
        /// <summary>Stop the search clock.</summary>
        public void Stop()
        {
            Running = false;
        }
        /// <summary>Calculate the elapsed from the supplied state.</summary>
        public double Elapsed(double now) => Running ? Math.Max(0, now - began) : 0;
        /// <summary>Check whether the now allows submit.</summary>
        public bool CanSubmit(double now) => Running && Elapsed(now) >= DelaySeconds;
        /// <summary>Check the timed out condition for the now.</summary>
        public bool TimedOut(double now) => Running && Elapsed(now) >= DelaySeconds + SearchSeconds;
        /// <summary>Display the now.</summary>
        public string Display(double now)
        {
            var seconds = (int)Elapsed(now);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }

    public struct ShotIntent
    {
        public ShotKind kind;
        public bool attack, crossCourt;
        // A mouse shot: the requested landing point, button and charge. The authority plans its kind and contact,
        // keeping the local kind in aimedKind because the shared ShotKind has no lob.
        public bool aimed;
        public UnityEngine.Vector3 target;
        public float charge, overhold;
        public PickleVerse.LocalMatch.ShotFamily family;
        public PickleVerse.LocalMatch.ShotKind aimedKind;
    }

}
