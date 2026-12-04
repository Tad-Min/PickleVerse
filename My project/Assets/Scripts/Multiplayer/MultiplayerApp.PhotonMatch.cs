// Mục đích tệp: thành phần nhiều người chơi App Photon trận đấu.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public sealed partial class MultiplayerApp
    {
        /// <summary>Create the match.</summary>
        async Task CreateMatchAsync(bool custom, int generation, List<RoomMember> customMembers = null)
        {
            var session = PhotonSession.Create("Photon Match");
            try
            {
                await session.StartAsync("PKV-" + Guid.NewGuid().ToString("N"), PlayerId, Room?.Region ?? Settings.photonRegion, new PhotonRoomData { mode = Mode, custom = custom, expectedPlayers = customMembers?.Count ?? 0, phase = "searching", night = PickleVerse.LocalMatch.BotMatchLaunchSettings.Night, venue = (CourtVenue)UnityEngine.Random.Range(0, 2) }, StatePrefab);
                if (generation == operation)
                    await session.ReserveAsync(customMembers ?? Members());
                if (generation != operation)
                {
                    await session.LeaveAsync();
                    return;
                }
                AttachMatch(session);
                if (Room != null)
                {
                    lastPartyMatch = session.Id;
                    Room.Lobby.Command("match", session.Id);
                }
            }
            catch
            {
                await session.LeaveAsync();
                throw;
            }
        }
        /// <summary>Join the match.</summary>
        async Task JoinMatchAsync(string name, string region, int generation, MatchRoster restoredRoster = null)
        {
            if (joining)
                return;
            joining = true;
            var session = PhotonSession.Create("Photon Match");
            // Joining an in-progress Fusion session can load its court before JoinAsync
            // returns. Expose the runner/roster now so court components can bind safely.
            if (restoredRoster != null)
            {
                Match = session;
                canonicalRoster = Roster = restoredRoster;
            }
            try
            {
                await session.JoinAsync(name, PlayerId, region, false);
                Mode = session.Data.mode;
                await session.ReserveAsync(MatchReservation(session));
                if (generation != operation)
                {
                    await session.LeaveAsync();
                    return;
                }
                AttachMatch(session);
                if (Room != null && IsCaptain)
                {
                    lastPartyMatch = session.Id;
                    Room.Lobby.Command("match", session.Id);
                }
            }
            catch
            {
                if (Match == session)
                {
                    Match = null;
                    Roster = null;
                    canonicalRoster = null;
                }
                await session.LeaveAsync();
                throw;
            }
            finally
            {
                joining = false;
            }
        }
        /// <summary>Return the match reservation for multiplayer app.</summary>
        List<RoomMember> MatchReservation(PhotonSession session) =>
            session.Data.custom && IsCaptain ? Members() : new List<RoomMember> { Self() };

        /// <summary>Attach the match.</summary>
        void AttachMatch(PhotonSession session)
        {
            Match = session;
            session.Changed += MatchChanged;
            session.SceneStarted += SceneStarted;
            session.PeerLeft += (r, p) =>
            {
                if (!closing && State == FlowState.InMatch && session.IsHost)
                    NetworkMatch.Instance?.ReserveDisconnected((ulong)p.RawEncoded);
            };
            session.Stopped += reason =>
            {
                if (Match == session && !closing && !quitting && !reconnecting && stagingRequest == null)
                {
                    if (State == FlowState.Results)
                        _ = Safe(KeepFinishedResultAsync());
                    else if (State == FlowState.InMatch)
                        _ = Safe(ReconnectAsync(session));
                    else
                        _ = Safe(ReturnToRoomAsync("Mất kết nối Photon."));
                }
            };
            connectingUntil = Time.realtimeSinceStartupAsDouble + 30;
            MatchChanged();
        }
        /// <summary>Handle the match changed event and stop the active operation.</summary>
        void MatchChanged()
        {
            if (Match == null || closing)
                return;
            Roster = canonicalRoster ?? Match.Data.Roster(Match.Runner.SessionInfo.Region);
            foreach (var seat in Match.Data.seats.Where(s => s.peer != 0))
            {
                ulong key = (ulong)seat.peer;
                bool joined = !ClientIdentities.ContainsKey(key);
                clientIdentities[key] = seat.member.id;
                if (joined)
                    PeerConnected?.Invoke(key);
            }
            if (Match.Data.phase == "ready" && State != FlowState.InMatch && State != FlowState.Results)
            {
                if (stagingRequest == null)
                {
                    stagingRequest = OnlineRequest();
                    clock.Stop();
                    connectingUntil = Time.realtimeSinceStartupAsDouble + 30;
                    SetState(FlowState.Connecting, "Đang kiểm tra chỗ trên máy chủ…");
                    Debug.Log($"[Matchmaking] Staged search={rankedSearchId} match={Roster.matchId} humans={Roster.HumanCount}");
                }
            }
            Changed?.Invoke();
        }

        /// <summary>Start the external loading overlay when the current match runner begins loading.</summary>
        void SceneStarted(NetworkRunner runner)
        {
            if (Match?.Runner == runner && Match.Data.phase == "loading")
                PickleVerse.Settings.SceneLoading.BeginExternal("MultiplayerCourt");
        }
        /// <summary>Close the outcome for multiplayer app.</summary>
        async Task ReconnectAsync(PhotonSession previous)
        {
            if (reconnecting)
                return;
            reconnecting = true;
            string name = previous.Id, region = previous.Region;
            var previousRoster = Roster;
            int generation = operation;
            MultiplayerCinematic retainedCourt = null;
            try
            {
#if !UNITY_SERVER
                // Fusion invokes Stopped before despawning actors and unloading the court.
                if (previous.IsDedicated)
                {
                    retainedCourt = CaptureOutcomeCourt(NetworkMatch.Instance);
                    if (retainedCourt)
                        retainedCourt.HoldForResult();
                }
#endif
                SetState(FlowState.Reconnecting, "Đang kết nối lại, tối đa 30 giây…");
                double deadline = Time.realtimeSinceStartupAsDouble + Settings.reconnectSeconds;
                await LeaveMatchAsync();
                if (previous.IsDedicated)
                {
                    await RejoinDedicatedAsync(previousRoster.matchId, generation, fromMenu: false, retainedCourt);
                    return;
                }
                while (generation == operation && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    try
                    {
                        await JoinMatchAsync(name, region, generation, previousRoster);
                        SetState(FlowState.InMatch, "Đã kết nối lại.");
                        return;
                    }
                    catch
                    {
                        await Task.Delay(1000);
                    }
                }
                await ReturnToRoomAsync("Không thể kết nối lại trận.");
            }
            finally
            {
                if (retainedCourt && outcome != retainedCourt)
                    retainedCourt.CloseOutcome();
                reconnecting = false;
            }
        }

        /// <summary>Leave the match.</summary>
        async Task LeaveMatchAsync()
        {
            var old = Match;
            Match = null;
            stagingRequest = null;
            readyTicket = null;
            declineRequested = false;
            partyConfirmed = false;
            onlineAuthorityMode = "shared";
            serverReadyUntil = nextReadyPoll = 0;
            if (old != null)
            {
                old.Changed -= MatchChanged;
                old.SceneStarted -= SceneStarted;
                await old.LeaveAsync();
            }
            Roster = null;
            canonicalRoster = null;
            clientIdentities.Clear();
            courtLoading = false;
            PickleVerse.Settings.SceneLoading.CancelExternal();
        }

        /// <summary>Notify the ready flow that the court has finished its local load.</summary>
        public void CourtLoaded()
        {
            SetState(FlowState.Connecting, "Chờ mọi người tải xong sân…");
        }
        /// <summary>Handle the match started event and stop the active operation.</summary>
        public void MatchStarted()
        {
            if (State == FlowState.Results)
                return;
            clock.Stop();
            stagingRequest = null;
            readyTicket = null;
            if (Match?.IsDedicated == true) Match.MarkDedicatedPlaying();
            else if (Match?.IsHost == true)
                Match.Lobby.Command("playing", "");
            SetState(FlowState.InMatch, "Trận đã bắt đầu.");
        }
    }
}
