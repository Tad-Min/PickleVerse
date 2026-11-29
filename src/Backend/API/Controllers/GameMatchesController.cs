using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse;
using PickleVerse.Multiplayer;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes ranked matchmaking, bot matches, and online match lifecycle operations.</summary>
[ApiController]
[Authorize]
[Route("api/Game")]
public sealed class GameMatchesController(IGameMatchService matches, IMembershipService membership) : ControllerBase
{
    Guid Player => User.GetPlayerId();

    /// <summary>Run a matchmaking operation after checking membership for the caller and supplied players.</summary>
    async Task<T> MemberAction<T>(Func<Task<T>> action, params Guid[] otherPlayers)
    {
        await membership.Require([Player, .. otherPlayers]);
        return await action();
    }

    /// <summary>Extract valid human player UUIDs from the first four entries in the requested roster.</summary>
    static Guid[] RosterPlayers(OnlineMatchRequest request) => request.Roster?.members?
        .Take(4).Where(member => member != null && Guid.TryParse(member.id, out _) && !RankedBotAccounts.Contains(member.id))
        .Select(member => Guid.Parse(member.id)).ToArray() ?? [];

    /// <summary>Publish the ranked room so matched players can use its join information.</summary>
    [HttpPost("ranked/room-ready")]
    public Task<RankedSearchTicket> PublishRoom(RankedSearchRequest request) => MemberAction(() => matches.PublishRankedRoom(Player, request));
    /// <summary>Read the player's current ranked search status after verifying membership.</summary>
    [HttpPost("ranked/poll")]
    public Task<RankedSearchTicket> Poll(RankedSearchRequest request) => MemberAction(() => matches.PollRankedSearch(Player, request));
    /// <summary>Start the player's ranked search after checking membership for the requested party.</summary>
    [HttpPost("ranked/search")]
    public Task<RankedSearchTicket> Search(RankedSearchRequest request) =>
        MemberAction(() => matches.BeginRankedSearch(Player, request), request.Members?.Take(2).ToArray() ?? []);
    /// <summary>Cancel the player's active ranked search and return the resulting ticket.</summary>
    [HttpPost("ranked/cancel")]
    public Task<RankedSearchTicket> CancelSearch(RankedSearchRequest request) => matches.CancelRankedSearch(Player, request);
    /// <summary>Request a bot for the authenticated player's eligible ranked search.</summary>
    [HttpPost("ranked/bot")]
    public Task<RoomMember> Bot(RankedBotRequest request) => MemberAction(() => matches.AssignRankedBot(Player, request));
    /// <summary>Open a bot match and return the player's pending match state.</summary>
    [HttpPost("match/bot/start")]
    public Task<GameSnapshot> StartBot(MatchStartRequest request) => matches.StartBot(Player, request);
    /// <summary>Record a bot match result and apply eligible progression and rewards.</summary>
    [HttpPost("match/bot/complete")]
    public Task<GameSnapshot> FinishBot(MatchFinishRequest request) => matches.FinishBot(Player, request);
    /// <summary>Open or inspect online match consent without accepting on behalf of the caller.</summary>
    [HttpPost("match/online/offer")]
    public Task<OnlineMatchTicket> OfferOnline(OnlineMatchRequest request) => MemberAction(() => matches.OfferOnline(Player, request), RosterPlayers(request));
    /// <summary>Record the caller's consent for their seat in the proposed online match.</summary>
    [HttpPost("match/online/prepare")]
    public Task<OnlineMatchTicket> PrepareOnline(OnlineMatchRequest request) => MemberAction(() => matches.PrepareOnline(Player, request), RosterPlayers(request));
    /// <summary>Move an eligible, accepted online match to the playing state.</summary>
    [HttpPost("match/online/start")]
    public Task<OnlineMatchTicket> StartOnline(OnlineMatchRequest request) => MemberAction(() => matches.StartOnline(Player, request), RosterPlayers(request));
    /// <summary>Accept a participant result and finalize the match when the required results agree.</summary>
    [HttpPost("match/online/report")]
    public Task<GameSnapshot> ReportOnline(MatchFinishRequest request) => matches.ReportOnline(Player, request);
    /// <summary>Cancel a pending match or process a participant leaving an active online match.</summary>
    [HttpPost("match/online/leave")]
    public Task<GameSnapshot> LeaveOnline(OnlineMatchCommand request) => matches.LeaveOnline(Player, request);
    /// <summary>Update a participant's connection timestamp and check for expired reconnect windows.</summary>
    [HttpPost("match/online/heartbeat")]
    public Task<GameSnapshot> HeartbeatOnline(OnlineMatchCommand request) => matches.HeartbeatOnline(Player, request);
}
