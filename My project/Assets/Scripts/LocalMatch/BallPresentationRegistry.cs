// Mục đích tệp: thành phần bóng Presentation bộ đăng ký.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// Presentation-only hooks for cosmetic ball effects (paddle-skin trails, Assets/VFX). Match modes register the ball
    /// they render; <see cref="MatchActor"/> reports successful contacts. Nothing here feeds back into rules, physics,
    /// networking or replays.
    /// </summary>
    public static class BallPresentationRegistry
    {
        /// <summary>A rendered match ball and its trail (the trail may be null).</summary>
        public static event Action<Transform, TrailRenderer> BallRegistered;
        /// <summary>An actor's paddle made a successful contact at a world position.</summary>
        public static event Action<MatchActor, Vector3> SuccessfulContact;

        /// <summary>Register the ball.</summary>
        public static void Register(Transform ball, TrailRenderer trail)
        {
            if (ball)
                BallRegistered?.Invoke(ball, trail);
        }

        /// <summary>Report the contact.</summary>
        internal static void ReportContact(MatchActor actor, Vector3 point)
        {
            try { SuccessfulContact?.Invoke(actor, point); }
            catch (Exception error) { Debug.LogException(error); }   // a cosmetic listener must never break a rally
        }
    }
}
