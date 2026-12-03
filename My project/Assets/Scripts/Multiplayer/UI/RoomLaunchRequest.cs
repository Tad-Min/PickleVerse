// Mục đích tệp: thành phần phòng khởi chạy Request.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using System;
namespace PickleVerse.Multiplayer.UI
{
    public enum RoomLaunchAction { None, CreateSingles, CreateDoubles, Join }
    /// <summary>One-shot navigation intent, consumed by the room presenter after identity initialization.</summary>
    public static class RoomLaunchRequest
    {
        public static RoomLaunchAction Action { get; private set; }
        public static string Code { get; private set; }
        public static string Region { get; private set; }
        /// <summary>Create the mode.</summary>
        public static void Create(PlayMode mode)
        {
            Clear();
            Action = mode == PlayMode.Singles ? RoomLaunchAction.CreateSingles : RoomLaunchAction.CreateDoubles;
        }
        /// <summary>Join the code.</summary>
        public static void Join(string code, string region = null)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Nhập mã phòng trước.", nameof(code));
            Action = RoomLaunchAction.Join;
            Code = code.Trim().ToUpperInvariant();
            Region = region;
        }
        /// <summary>Consume the code.</summary>
        public static RoomLaunchAction Consume(out string code) => Consume(out code, out _);
        /// <summary>Consume the code.</summary>
        public static RoomLaunchAction Consume(out string code, out string region)
        {
            var action = Action;
            code = Code;
            region = Region;
            Clear();
            return action;
        }
        /// <summary>Clear the room launch request state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Action = RoomLaunchAction.None;
            Code = Region = null;
        }
    }
}
