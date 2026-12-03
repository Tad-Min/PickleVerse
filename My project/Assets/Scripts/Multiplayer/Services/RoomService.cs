// Mục đích tệp: thành phần phòng dịch vụ.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;

namespace PickleVerse.Multiplayer.Services
{
    /// <summary>Room use cases, independent of Canvas, buttons and Unity scene hierarchy.</summary>
    public sealed class RoomService : IRoomService
    {
        readonly IRoomBackend backend;
        readonly IPlayerIdentityService identity;
        public IMultiplayerState State => backend;
        /// <summary>Create the room service from the supplied backend, identity.</summary>
        public RoomService(IRoomBackend backend, IPlayerIdentityService identity)
        {
            this.backend = backend;
            this.identity = identity;
        }

        /// <summary>Open the profile.</summary>
        public Task OpenAsync(string profile, string name) => backend.ExecuteAsync(async () =>
        {
            backend.DisplayName = identity.ResolveName(name);
            await backend.PlayAsync(profile);
        });
        /// <summary>Set the name.</summary>
        public Task SetNameAsync(string name) => backend.ExecuteAsync(() => backend.UpdateNameAsync(identity.ResolveName(name)));
        /// <summary>Select the singles.</summary>
        public Task SelectSinglesAsync() => Switch(PlayMode.Singles, false);
        /// <summary>Select the doubles.</summary>
        public Task SelectDoublesAsync() => Switch(PlayMode.Doubles, false);
        /// <summary>Select the custom.</summary>
        public Task SelectCustomAsync(PlayMode mode) => Switch(mode, true);
        /// <summary>Switch the mode.</summary>
        Task Switch(PlayMode mode, bool custom) => backend.ExecuteAsync(() => backend.SwitchRoomAsync(mode, custom));
        /// <summary>Join the code.</summary>
        public Task JoinAsync(string code) => backend.ExecuteAsync(() =>
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new InvalidOperationException("Nhập mã phòng trước.");
            return backend.JoinRoomAsync(code);
        });
        /// <summary>Request the position swap.</summary>
        public void RequestPositionSwap(string id, string playerId, int roomEpoch) => backend.RequestPositionSwap(id, playerId, roomEpoch);
        /// <summary>Respond the to position swap.</summary>
        public void RespondToPositionSwap(string id, bool accepted) => backend.RespondToPositionSwap(id, accepted);
        /// <summary>Remove the room service.</summary>
        public Task KickAsync(string id) => backend.ExecuteAsync(() => backend.KickAsync(id));
        /// <summary>Start the custom.</summary>
        public Task StartCustomAsync() => backend.ExecuteAsync(backend.StartCustomAsync);
        /// <summary>Leave the room service.</summary>
        public Task LeaveAsync() => backend.ExecuteAsync(async () =>
        {
            await backend.LeaveRoomAsync();
            backend.SetNotice("Đã rời phòng.");
        });
    }
}
