using Entities.Game;
using PickleVerse.Multiplayer;

namespace Services.Interfaces;

// Hợp đồng nghiệp vụ mà GameMatchesController gọi tới. Các hàm ở đây điều phối
// tìm trận, xác nhận roster, chơi trận và chốt kết quả; controller không tự ghi DB.
public interface IGameMatchService
{
    /// <summary>Open a bot match and return the player's pending match state.</summary>
    Task<GameSnapshot> StartBot(Guid id, MatchStartRequest request);
    /// <summary>Record a bot match result and apply eligible progression and rewards.</summary>
    Task<GameSnapshot> FinishBot(Guid id, MatchFinishRequest request);
    /// <summary>Open or inspect online match consent without accepting on behalf of the caller.</summary>
    Task<OnlineMatchTicket> OfferOnline(Guid id, OnlineMatchRequest request);
    /// <summary>Record the caller's consent for their seat in the proposed online match.</summary>
    Task<OnlineMatchTicket> PrepareOnline(Guid id, OnlineMatchRequest request);
    /// <summary>Move an eligible, accepted online match to the playing state.</summary>
    Task<OnlineMatchTicket> StartOnline(Guid id, OnlineMatchRequest request);
    /// <summary>Accept a participant result and finalize the match when the required results agree.</summary>
    Task<GameSnapshot> ReportOnline(Guid id, MatchFinishRequest request);
    /// <summary>Cancel a pending match or process a participant leaving an active online match.</summary>
    Task<GameSnapshot> LeaveOnline(Guid id, OnlineMatchCommand request);
    /// <summary>Update a participant's connection timestamp and check for expired reconnect windows.</summary>
    Task<GameSnapshot> HeartbeatOnline(Guid id, OnlineMatchCommand request);
    /// <summary>Validate the players and create or resume their ranked matchmaking entry.</summary>
    Task<RankedSearchTicket> BeginRankedSearch(Guid id, RankedSearchRequest request);
    /// <summary>Refresh the ranked search and form a match if compatible players are available.</summary>
    Task<RankedSearchTicket> PollRankedSearch(Guid id, RankedSearchRequest request);
    /// <summary>Publish the assigned matchmaking room and return the refreshed search ticket.</summary>
    Task<RankedSearchTicket> PublishRankedRoom(Guid id, RankedSearchRequest request);
    /// <summary>Cancel a ranked search and reconcile any pending assignment or reservation.</summary>
    Task<RankedSearchTicket> CancelRankedSearch(Guid id, RankedSearchRequest request);
    /// <summary>Assign a bot to the ranked search after its fallback delay and eligibility checks.</summary>
    Task<RoomMember> AssignRankedBot(Guid id, RankedBotRequest request);
}
