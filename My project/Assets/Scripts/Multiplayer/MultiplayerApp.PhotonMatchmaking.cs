// Mục đích tệp: thành phần nhiều người chơi App Photon ghép trận.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using PickleVerse.Multiplayer.Services;
using PickleVerse.Progression;
using PickleVerse.Services;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public sealed partial class MultiplayerApp
    {
        readonly HashSet<string> ignored = new HashSet<string>();
        PhotonSession browser;

        double rankedBotDeadline = double.PositiveInfinity;
        string rankedSearchId = "";
        bool startingSearch;
        [Serializable]
        sealed class RankedSearchTicket { public double remainingSeconds; public bool roomReady; public PickleVerse.Services.Api.RankedSearchState state; public string matchId, session, hostPlayerId, region; public MatchRoster roster; }
        RankedSearchTicket initialDoublesAssignment;
        double assignmentObserved;

        bool InSearchQueue => State == FlowState.Delay || State == FlowState.Searching;
        public bool SearchClockVisible => InSearchQueue && assignmentObserved == 0 && stagingRequest == null;

        /// <summary>Find the multiplayer app.</summary>
        public Task FindAsync()
        {
            if (State != FlowState.WaitingRoom || Custom || !IsCaptain)
                return Task.CompletedTask;
            return BeginQueueAsync(true);
        }
        /// <summary>Begin the queue.</summary>
        async Task BeginQueueAsync(bool captain)
        {
            CancelLocal();
            int generation = operation;
            ignored.Clear();
            searchBegan = Time.realtimeSinceStartupAsDouble;
            rankedBotDeadline = double.PositiveInfinity;
            assignmentObserved = 0;
            clock.Start(searchBegan);
            startingSearch = true;
            SetState(FlowState.Delay, "Đang vào hàng chờ trực tuyến…");
            if (captain)
                Room?.Lobby.Command("search", "");
            string key = rankedSearchId = Guid.NewGuid().ToString("N");
            try
            {
                var ticket = await AccountRuntime.Ensure().Account.SendAuthorizedAsync<RankedSearchTicket>("POST", "api/Game/ranked/search", new
                {
                    SearchId = Guid.Parse(key),
                    Mode = Mode.ToString(),
                    Region = Room?.Region ?? Settings.photonRegion,
                    Protocol = MultiplayerSceneConfiguration.ProtocolVersion,
                    Group = Room?.Id ?? PlayerId,
                    Members = Members().Select(m => Guid.Parse(m.id)).ToArray()
                });
                if (generation != operation)
                {
                    await CancelRankedTicketAsync(key);
                    return;
                }
                rankedBotDeadline = Time.realtimeSinceStartupAsDouble + ticket.remainingSeconds;
                if (Mode == PlayMode.Doubles && ticket.state == PickleVerse.Services.Api.RankedSearchState.Matched)
                    initialDoublesAssignment = ticket;
                SetState(FlowState.Searching, "Đang tìm đối thủ trực tuyến…");
            }
            catch
            {
                try
                {
                    await CancelRankedTicketAsync(key);
                }
                catch (Exception) { }
                if (generation == operation)
                {
                    CancelLocal();
                    Room?.Lobby.Command("idle", "");
                    SetState(FlowState.WaitingRoom, "Chưa mở được lượt tìm trận trực tuyến.");
                }
                throw;
            }
            finally
            {
                if (generation == operation)
                    startingSearch = false;
            }
        }

        /// <summary>Poll the current ranked assignment and advance when a match or bot is available.</summary>
        async Task SearchStepAsync(int generation)
        {
            working = true;
            try
            {
                if (generation != operation || string.IsNullOrEmpty(rankedSearchId) || State == FlowState.Connecting)
                    return;
                var ticket = initialDoublesAssignment;
                initialDoublesAssignment = null;
                ticket ??= await AccountRuntime.Ensure().Account.SendAuthorizedAsync<RankedSearchTicket>("POST", "api/Game/ranked/poll", new { SearchId = Guid.Parse(rankedSearchId) });
                if (generation != operation)
                    return;
                if (ticket.state == PickleVerse.Services.Api.RankedSearchState.Matched)
                {
                    if (assignmentObserved == 0)
                    {
                        assignmentObserved = Time.realtimeSinceStartupAsDouble;
                        SetNotice("Đã ghép trận • Đang kết nối người chơi…");
                    }
                    if (Time.realtimeSinceStartupAsDouble - assignmentObserved > 45)
                    {
                        await CancelSearchAsync();
                        SetNotice("Hết thời gian tập hợp người chơi trong phòng trận. Hãy tìm lại.");
                        return;
                    }
                    if (Match == null)
                    {
                        if (ticket.hostPlayerId == PlayerId)
                            await CreateAssignedMatchAsync(ticket, generation);
                        else if (ticket.roomReady)
                        {
                            try
                            {
                                await JoinMatchAsync(ticket.session, ticket.region, generation);
                            }
                            catch (Exception)
                            {
                                if (generation == operation)
                                    SetNotice("Đang thử kết nối lại phòng trận…");
                            }
                        }
                    }
                }
                else if (ticket.state == PickleVerse.Services.Api.RankedSearchState.Cancelled)
                {
                    await CancelSearchAsync();
                    SetNotice("Lượt tìm trận đã hủy. Bạn có thể tìm lại.");
                    return;
                }
                else if (ticket.state == PickleVerse.Services.Api.RankedSearchState.Searching)
                {
                    if (Mode == PlayMode.Singles && ticket.remainingSeconds <= 0)
                    {
                        await AddRankedOpponentAsync(generation);
                        return;
                    }
                }
                await Task.Delay(1000);
            }
            catch (Exception error)
            {
                if (generation == operation)
                {
                    await CancelSearchAsync();
                    SetNotice("Lượt tìm trận đã dừng: " + error.Message);
                }
            }
            finally
            {
                working = false;
            }
        }
        /// <summary>Open the assigned Photon room for the server-selected ranked match.</summary>
        async Task CreateAssignedMatchAsync(RankedSearchTicket ticket, int generation)
        {
            var session = PhotonSession.Create("Photon Match");
            try
            {
                await session.StartAsync(ticket.session, PlayerId, ticket.region, new PhotonRoomData
                {
                    mode = Mode,
                    custom = false,
                    matchId = ticket.matchId,
                    expectedPlayers = ticket.roster.HumanCount,
                    assignment = ticket.roster,
                    phase = "searching",
                    night = ticket.roster.night,
                    venue = ticket.roster.venue
                }, StatePrefab);
                await session.ReserveAsync(MatchReservation(session));
                if (generation != operation)
                {
                    await session.LeaveAsync();
                    return;
                }
                AttachMatch(session);
                await AccountRuntime.Ensure().Account.SendAuthorizedAsync<RankedSearchTicket>("POST", "api/Game/ranked/room-ready", new { SearchId = Guid.Parse(rankedSearchId) });
            }
            catch
            {
                await session.LeaveAsync();
                throw;
            }
        }
        /// <summary>Request a fallback ranked opponent when the current search is eligible.</summary>
        async Task AddRankedOpponentAsync(int generation)
        {
            if (Match == null)
                await CreateMatchAsync(false, generation);
            var match = Match;
            if (generation != operation || match == null || !match.Lobby.TryBeginRankedFallback())
                return;
            try
            {
                await StopBrowser();
                var bot = await AccountRuntime.Ensure().Account.SendAuthorizedAsync<RoomMember>("POST", "api/Game/ranked/bot", new { SearchId = Guid.Parse(rankedSearchId), MatchId = Guid.Parse(match.Data.matchId), Session = match.Id });
                if (generation != operation || Match != match)
                    return;
                if (!RankedBotAccounts.Contains(bot.id))
                    throw new InvalidOperationException("Đối thủ dự phòng không thuộc danh sách tài khoản ảo.");
                match.Lobby.CompleteRankedFallback(bot);
            }
            catch
            {
                if (Match == match)
                    match.Lobby.ResumeHumanSearch();
                await Task.Delay(750);
                throw;
            }
        }
        /// <summary>Cancel a pending ranked ticket on the backend if one was issued.</summary>
        Task CancelRankedTicketAsync(string key) => string.IsNullOrEmpty(key) ? Task.CompletedTask : AccountRuntime.Ensure().Account.SendAuthorizedAsync<RankedSearchTicket>("POST", "api/Game/ranked/cancel", new { SearchId = Guid.Parse(key) });
        /// <summary>Return the int for multiplayer app.</summary>
        static int Int(SessionInfo session, string key) => session.Properties.TryGetValue(key, out var value) ? (int)value : int.MinValue;
        /// <summary>Check the bool condition for the session.</summary>
        static bool Bool(SessionInfo session, string key) => session.Properties.TryGetValue(key, out var value) && (bool)value;
        /// <summary>Check the compatible condition for the session.</summary>
        bool Compatible(SessionInfo session, bool expanded)
        {
            if (Mode != PlayMode.Singles)
                return true;
            var player = ProgressionRuntime.Instance.Player;
            return EloPolicy.PairingKeys(player.elo, player.rankLossStreak, expanded).Intersect(EloPolicy.PairingKeys(Int(session, "elo"), Int(session, "losses"), Bool(session, "expanded"))).Any();
        }

        /// <summary>Invalidate pending local search callbacks and stop the search timer.</summary>
        void CancelLocal()
        {
            operation++;
            startingSearch = false;
            initialDoublesAssignment = null;
            clock.Stop();
        }
        /// <summary>Close the temporary Photon lobby browser used for matchmaking.</summary>
        async Task StopBrowser()
        {
            var old = browser;
            browser = null;
            if (old != null)
                await old.LeaveAsync();
        }
        /// <summary>Cancel the search.</summary>
        public Task CancelSearchAsync() => CancelSearchAsync(notifyParty: true);
        /// <summary>Cancel the search.</summary>
        async Task CancelSearchAsync(bool notifyParty, string message = "Đã hủy tìm trận.")
        {
            if (closing) return;
            closing = true;
            CancelLocal();
            string key = rankedSearchId;
            rankedSearchId = "";
            try
            {
                if (AccountRuntime.Ensure().Account.IsSignedIn)
                {
                    if (key.Length > 0) await CancelRankedTicketAsync(key);
                    else if (stagingRequest != null && Roster != null && readyTicket?.phase != "PLAYING")
                        await ProgressionRuntime.Instance.CommandAsync("match/online/leave",
                            new { MatchId = Roster.matchId, RequestId = Guid.NewGuid().ToString("N") });
                }
            }
            finally
            {
                if (notifyParty) Room?.Lobby.Command("cancel", "");
                try
                {
                    await LeaveMatchAsync();
                    await StopBrowser();
                }
                finally
                {
                    lastPartyMatch = "";
                    closing = false;
                    SetState(FlowState.WaitingRoom, message);
                }
            }
        }
    }
}
