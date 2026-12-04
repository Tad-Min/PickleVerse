// Mục đích tệp: thành phần nhiều người chơi Interfaces.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PickleVerse.Multiplayer.Services
{
    /// <summary>Names are public player aliases. Authentication IDs remain stable for reconnect.</summary>
    public interface IPlayerIdentityService
    {
        string PlayerId { get; }
        string Profile { get; }
        string DisplayName { get; set; }
        /// <summary>Initialize the profile.</summary>
        Task InitializeAsync(string profile, string environment);
        /// <summary>Resolve the name.</summary>
        string ResolveName(string name);
    }

    public interface IMultiplayerState
    {
        event Action Changed;
        FlowState State { get; }
        PlayMode Mode { get; }
        bool Custom { get; }
        bool CustomStartBlocked { get; }
        bool IsCaptain { get; }
        bool Busy { get; }
        bool Searching { get; }
        string PlayerId { get; }
        string Notice { get; }
        string Elapsed { get; }
        string RoomCode { get; }
        /// <summary>Return the members for multiplayer state.</summary>
        List<RoomMember> Members();
    }

    /// <summary>Photon room operations used by the room service.</summary>
    public interface IRoomBackend : IMultiplayerState
    {
        string DisplayName { set; }
        /// <summary>Play the profile.</summary>
        Task PlayAsync(string profile);
        /// <summary>Switch the room.</summary>
        Task SwitchRoomAsync(PlayMode mode, bool custom);
        /// <summary>Join the room.</summary>
        Task JoinRoomAsync(string code);
        /// <summary>Update the name.</summary>
        Task UpdateNameAsync(string name);
        /// <summary>Request the position swap.</summary>
        void RequestPositionSwap(string id, string playerId, int roomEpoch);
        /// <summary>Respond the to position swap.</summary>
        void RespondToPositionSwap(string id, bool accepted);
        /// <summary>Remove the player ID.</summary>
        Task KickAsync(string playerId);
        /// <summary>Start the custom.</summary>
        Task StartCustomAsync();
        /// <summary>Leave the room.</summary>
        Task LeaveRoomAsync();
        /// <summary>Execute the action.</summary>
        Task ExecuteAsync(Func<Task> action);
        /// <summary>Set the notice.</summary>
        void SetNotice(string message);
    }

    public interface IMatchmakingBackend : IMultiplayerState
    {
        /// <summary>Find the matchmaking backend.</summary>
        Task FindAsync();
        /// <summary>Cancel the search.</summary>
        Task CancelSearchAsync();
        /// <summary>Execute the action.</summary>
        Task ExecuteAsync(Func<Task> action);
    }

    public interface IRoomService
    {
        IMultiplayerState State { get; }
        /// <summary>Open the profile.</summary>
        Task OpenAsync(string profile, string name);
        /// <summary>Set the name.</summary>
        Task SetNameAsync(string name);
        /// <summary>Select the singles.</summary>
        Task SelectSinglesAsync();
        /// <summary>Select the doubles.</summary>
        Task SelectDoublesAsync();
        /// <summary>Select the custom.</summary>
        Task SelectCustomAsync(PlayMode mode);
        /// <summary>Join the code.</summary>
        Task JoinAsync(string code);
        /// <summary>Request the position swap.</summary>
        void RequestPositionSwap(string id, string playerId, int roomEpoch);
        /// <summary>Respond the to position swap.</summary>
        void RespondToPositionSwap(string id, bool accepted);
        /// <summary>Remove the player ID.</summary>
        Task KickAsync(string playerId);
        /// <summary>Start the custom.</summary>
        Task StartCustomAsync();
        /// <summary>Leave the room service.</summary>
        Task LeaveAsync();
    }

    public interface IMatchmakingService
    {
        IMultiplayerState State { get; }
        /// <summary>Find the matchmaking service.</summary>
        Task FindAsync();
        /// <summary>Cancel the matchmaking service.</summary>
        Task CancelAsync();
    }
}
