// Mục đích tệp: thành phần nhiều người chơi App Photon sảnh.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Multiplayer.Services;
using PickleVerse.Progression;
using PickleVerse.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.Multiplayer
{
    public sealed partial class MultiplayerApp
    {
        string lastPartyMatch = "";
        int partyAuthority, partyMemberCount;
        bool partyWasSearching;

        /// <summary>Play the profile.</summary>
        public async Task PlayAsync(string profile)
        {
            RequirePaidPlay();
            navigation.Open();
            int page = navigation.Epoch;
            await InitializeAsync(profile);
            if (!navigation.IsCurrent(page))
                return;
            await LeaveRoomAsync();
            if (!navigation.IsCurrent(page))
                return;
            Mode = PlayMode.Singles;
            SetState(FlowState.WaitingRoom, "Đấu đơn • Bấm Tìm trận khi sẵn sàng.");
        }
        /// <summary>Select the mode.</summary>
        public Task SelectModeAsync(PlayMode mode) => SwitchRoomAsync(mode, false);
        /// <summary>Create the custom.</summary>
        public Task CreateCustomAsync(PlayMode mode) => SwitchRoomAsync(mode, true);
        /// <summary>Switch the room.</summary>
        public Task SwitchRoomAsync(PlayMode mode, bool custom) => roomOperations.Run(() => SwitchRoomCoreAsync(mode, custom));
        /// <summary>Switch the room core.</summary>
        async Task SwitchRoomCoreAsync(PlayMode mode, bool custom)
        {
            RequirePaidPlay();
            if (State != FlowState.WaitingRoom)
                throw new InvalidOperationException("Hủy tìm trận trước khi đổi phòng.");
            if (mode != PlayMode.Singles && mode != PlayMode.Doubles)
                throw new InvalidOperationException("Chế độ không hợp lệ.");
            int generation = operation, page = navigation.Epoch;
            await LeaveAttachedRoomAsync();
            if (generation != operation || !navigation.IsCurrent(page))
                return;
            Mode = mode;
            if (custom || mode == PlayMode.Doubles)
            {
                var session = PhotonSession.Create("Photon Party");
                try
                {
                    await session.StartAsync(Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(), PlayerId, Settings.photonRegion, new PhotonRoomData { party = true, custom = custom, mode = mode, phase = "idle" }, StatePrefab);
                    if (generation != operation || !navigation.IsCurrent(page))
                    {
                        await session.LeaveAsync();
                        return;
                    }
                    await session.ReserveAsync(new List<RoomMember> { Self() });
                    if (generation != operation || !navigation.IsCurrent(page))
                    {
                        await session.LeaveAsync();
                        return;
                    }
                    AttachRoom(session);
                }
                catch
                {
                    await session.LeaveAsync();
                    throw;
                }
            }
            SetState(FlowState.WaitingRoom, custom ? "Chia sẻ mã phòng để mời bạn bè." : "Sẵn sàng tìm trận.");
        }
        /// <summary>Join the room.</summary>
        public Task JoinRoomAsync(string code) => JoinRoomAsync(code, null);
        /// <summary>Join the room.</summary>
        public Task JoinRoomAsync(string code, string region) => roomOperations.Run(() => JoinRoomCoreAsync(code, region));
        /// <summary>Join the room core.</summary>
        async Task JoinRoomCoreAsync(string code, string region)
        {
            RequirePaidPlay();
            if (Searching)
                throw new InvalidOperationException("Hủy tìm trận trước.");
            if (string.IsNullOrWhiteSpace(code))
                throw new InvalidOperationException("Nhập mã phòng trước.");
            string name = code.Trim().ToUpperInvariant();
            if (Room?.Code == name && Room.Runner && Room.Runner.IsRunning)
            {
                SetNotice("Bạn đang ở trong phòng này.");
                return;
            }
            int generation = operation, page = navigation.Epoch;
            // Check whether the current state allows switch.
            bool CanSwitch() => generation == operation && navigation.IsCurrent(page) && !Searching;
            await InitializeAsync(PlayerId);
            if (!CanSwitch())
                return;
            if (string.IsNullOrWhiteSpace(region))
            {
                var client = new RoomInvitationClient(AccountRuntime.Ensure().Account);
                try { region = (await client.JoinInfoAsync(name)).Region; }
                catch (PickleVerse.Services.Api.ApiException e) when (e.StatusCode == 404 || e.StatusCode == 0 || e.StatusCode >= 500)
                {
                    // Hosts that have not published presence can still be reached by code in the configured region.
                }
            }
            string targetRegion = string.IsNullOrWhiteSpace(region) ? Settings.photonRegion : region.Trim().ToLowerInvariant();
            SetNotice("Đang kết nối tới phòng…");
            const int attempts = 3;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                if (attempt > 0) await Task.Delay(350 * attempt);
                if (!CanSwitch()) return;
                var session = PhotonSession.Create("Photon Party");
                try
                {
                    await session.JoinAsync(name, PlayerId, targetRegion, true);
                    if (!CanSwitch()) return;
                    if (!session.Data.party || session.Data.phase != "idle")
                        throw new InvalidOperationException("Phòng đang tìm hoặc đang chơi.");
                    var member = Self();
                    member.group = session.Id;
                    await session.ReserveAsync(new List<RoomMember> { member });
                    if (!CanSwitch()) return;
                    // Keep the existing room until the target host has confirmed the new seat.
                    await LeaveAttachedRoomAsync();
                    if (!CanSwitch()) return;
                    if (!session.Runner || !session.Runner.IsRunning)
                        throw new InvalidOperationException("Phòng Photon đã ngắt kết nối.");
                    Mode = session.Data.mode;
                    AttachRoom(session);
                    SetState(FlowState.WaitingRoom, "Đã tham gia phòng.");
                    RoomChanged();
                    return;
                }
                catch (PhotonJoinException error) when (attempt + 1 < attempts && error.CanRetryRoom)
                {
                    // Photon can report the previous open/capacity state while a peer is leaving.
                }
                finally
                {
                    if (Room != session) await session.LeaveAsync();
                }
            }
        }

        /// <summary>Attach the room.</summary>
        void AttachRoom(PhotonSession session)
        {
            Room = session;
            partyAuthority = session.Data.authority;
            partyMemberCount = session.Data.seats.Count;
            partyWasSearching = session.Data.phase == "searching";
            session.Changed += RoomChanged;
            session.Stopped += reason =>
            {
                if (Room == session && !closing)
                    _ = Safe(ClosePartyAsync("Mất kết nối phòng chờ."));
            };
            RoomInvitationsRuntime.Instance?.RoomPresenceChanged();
        }
        /// <summary>Create the room member for multiplayer app.</summary>
        RoomMember Self() => new RoomMember { id = PlayerId, name = DisplayName, gender = Gender, elo = ProgressionRuntime.Instance.Player.elo, team = 0, group = Room?.Id ?? PlayerId, paddleId = ProgressionRuntime.Instance.Snapshot.inventory.equippedPaddle };
        /// <summary>Return the members for multiplayer app.</summary>
        public List<RoomMember> Members() => Room == null ? new List<RoomMember> { Self() } : Room.Data.seats.Select(s => s.member).ToList();
        /// <summary>Update the name.</summary>
        public async Task UpdateNameAsync(string name)
        {
            if (Room != null || Searching)
                throw new InvalidOperationException("Rời phòng trước khi đổi tên.");
            await AccountRuntime.Ensure().Account.UpdateProfileAsync(new PickleVerse.Services.Api.UpdateProfileRequest { PlayerName = identity.ResolveName(name) });
            await ProgressionRuntime.Instance.ReloadAsync();
            await identity.InitializeAsync(PlayerId, Settings.environment);
            Changed?.Invoke();
        }
        /// <summary>Position the swap lobby.</summary>
        PhotonRoomState PositionSwapLobby()
        {
            if (!Custom || Room.Closing || !Room.Runner || !Room.Runner.IsRunning ||
                !Room.Lobby || Room.Data.phase != "idle" || State != FlowState.WaitingRoom || Busy || navigation.Leaving)
                throw new InvalidOperationException("Phòng hiện chưa thể đổi vị trí.");
            return Room.Lobby;
        }
        /// <summary>Request the position swap.</summary>
        public void RequestPositionSwap(string id, string playerId, int roomEpoch)
        {
            var lobby = PositionSwapLobby();
            if (lobby.Data.positionEpoch != roomEpoch || playerId == PlayerId || !lobby.Data.seats.Any(seat => seat.member.id == playerId))
                throw new InvalidOperationException("Vị trí người chơi đã thay đổi. Hãy chọn lại.");
            if (lobby.Data.positionSwap != null)
                throw new InvalidOperationException("Đang có yêu cầu đổi vị trí trong phòng.");
            lobby.RequestPositionSwap(id, playerId, roomEpoch);
        }
        /// <summary>Respond the to position swap.</summary>
        public void RespondToPositionSwap(string id, bool accepted)
        {
            var lobby = PositionSwapLobby();
            var offer = lobby.Data.positionSwap;
            if (offer == null || offer.id != id || offer.targetId != PlayerId)
                throw new InvalidOperationException("Yêu cầu đổi vị trí đã hết hiệu lực.");
            lobby.RespondToPositionSwap(id, accepted);
        }
        /// <summary>Remove the multiplayer app.</summary>
        public Task KickAsync(string id)
        {
            if (!Custom || !IsCaptain || State != FlowState.WaitingRoom)
                throw new InvalidOperationException("Không có quyền mời ra.");
            Room.Lobby.Kick(id);
            return Task.CompletedTask;
        }
        /// <summary>Leave the room.</summary>
        public async Task LeaveRoomAsync()
        {
            await roomOperations.DrainAsync();
            await LeaveAttachedRoomAsync();
        }
        /// <summary>Leave the attached room.</summary>
        async Task LeaveAttachedRoomAsync()
        {
            if (Searching)
                await Safe(CancelSearchAsync(notifyParty: false));
            var room = Room;
            if (room == null)
                return;
            room.Changed -= RoomChanged;
            Room = null;
            RoomInvitationsRuntime.Instance?.RoomPresenceChanged();
            await room.LeaveAsync();
        }
        /// <summary>Read the updated room state and notify the room presentation.</summary>
        void RoomChanged()
        {
            if (Room == null || closing)
                return;
            var data = Room.Data;
            if (Room.Rejected != null)
            {
                _ = Safe(ClosePartyAsync(Room.Rejected));
                return;
            }
            bool changedHost = partyAuthority != data.authority;
            bool memberLeft = partyMemberCount > data.seats.Count;
            bool stoppedSearching = partyWasSearching && data.phase == "idle" && (changedHost || memberLeft || data.custom);
            partyAuthority = data.authority;
            partyMemberCount = data.seats.Count;
            partyWasSearching = data.phase == "searching";
            RoomInvitationsRuntime.Instance?.RoomPresenceChanged();

            bool preparing = State == FlowState.Connecting && !courtLoading && Match?.IsDedicated != true && readyTicket?.phase != "PLAYING";
            if (stoppedSearching && (InSearchQueue || preparing || joining && lastPartyMatch.Length > 0))
            {
                _ = Safe(CancelSearchAsync(notifyParty: false, message: data.notice.Length > 0 ? data.notice : "Đã hủy tìm trận."));
                return;
            }
            if (!Custom && data.phase == "searching" && !IsCaptain && State == FlowState.WaitingRoom && !startingSearch)
                _ = Safe(BeginQueueAsync(false));
            if (Custom && State != FlowState.Results && data.matchSession.Length > 0 && data.matchSession != lastPartyMatch && !working && !joining && (Match == null || !IsCaptain && Match.Id != data.matchSession))
            {
                lastPartyMatch = data.matchSession;
                _ = Safe(FollowPartyMatchAsync(data.matchSession, Room.Region, operation));
            }
            if (data.phase == "idle" && InSearchQueue && !IsCaptain)
                _ = Safe(CancelSearchAsync(notifyParty: false));
            if (changedHost && State == FlowState.WaitingRoom)
                SetNotice(IsCaptain ? "Bạn là chủ phòng." : "Đã chuyển chủ phòng.");
            else
                Changed?.Invoke();
        }
        /// <summary>Process follow party match and update the working.</summary>
        async Task FollowPartyMatchAsync(string name, string region, int generation)
        {
            working = true;
            try
            {
                if (Match != null)
                    await LeaveMatchAsync();
                await JoinMatchAsync(name, region, generation);
            }
            finally
            {
                working = false;
            }
        }
        /// <summary>Close the party.</summary>
        async Task ClosePartyAsync(string reason)
        {
            if (closing)
                return;
            closing = true;
            try
            {
                var room = Room;
                Room = null;
                RoomInvitationsRuntime.Instance?.RoomPresenceChanged();
                // A guest reading the summary of a finished match keeps it until they choose
                // VỀ PHÒNG CHỜ or VỀ MENU; only the party that the host closed is left now.
                if (State == FlowState.Results)
                {
                    if (room != null)
                        await room.LeaveAsync();
                    SetNotice(reason);
                    return;
                }
                CancelLocal();
                bool leftCourt = Match != null || State == FlowState.InMatch || State == FlowState.Reconnecting || State == FlowState.Results;
                await LeaveMatchAsync();
                if (room != null)
                    await room.LeaveAsync();
                SetState(FlowState.WaitingRoom, reason);
                // Leaving the match unloads the court. Without the room scene the player would stay on
                // Fusion's empty scene, with no EventSystem and the last court frame still on screen (D-29).
                if (leftCourt)
                    await ShowRoomSceneAsync();
            }
            finally
            {
                closing = false;
            }
        }
        /// <summary>Show the room scene.</summary>
        async Task ShowRoomSceneAsync()
        {
            var scene = SceneManager.GetSceneByName(RoomSceneName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                await SceneManager.LoadSceneAsync(RoomSceneName, LoadSceneMode.Additive);
                scene = SceneManager.GetSceneByName(RoomSceneName);
            }
            if (scene.IsValid() && scene.isLoaded)
                SceneManager.SetActiveScene(scene);
        }

        /// <summary>Start the custom.</summary>
        public async Task StartCustomAsync()
        {
            var room = Room;
            if (!Custom || !IsCaptain || State != FlowState.WaitingRoom || !room.Lobby || room.Closing)
                return;
            var members = room.Lobby.BeginCustomMatch();
            CancelLocal();
            int generation = operation;
            SetState(FlowState.Connecting, "Đang chuẩn bị trận…");
            try
            {
                await CreateMatchAsync(true, generation, members);
            }
            catch (Exception)
            {
                if (generation != operation || Room != room)
                    return;
                SetState(FlowState.WaitingRoom, "Chưa thể chuẩn bị trận.");
                if (room.IsHost && room.Data.phase == "searching")
                    room.Lobby.Command("idle", "");
                throw;
            }
        }

        /// <summary>Return to room.</summary>
        public async Task ReturnToRoomAsync(string message)
        {
            if (closing)
                return;
            closing = true;
            try
            {
                CancelLocal();
                string ticket = rankedSearchId;
                rankedSearchId = "";
                if (AccountRuntime.Ensure().Account.IsSignedIn)
                    await Safe(CancelRankedTicketAsync(ticket));
                await LeaveMatchAsync();
                await StopBrowser();
                lastPartyMatch = "";
                if (Room != null && Room.IsHost)
                    Room.Lobby.Command("idle", "");
                SetState(FlowState.WaitingRoom, message);
                await ShowRoomSceneAsync();
            }
            finally
            {
                closing = false;
            }
        }
        /// <summary>Leave the game.</summary>
        public async Task LeaveGameAsync()
        {
            await ForfeitOnlineMatchAsync();
            NetworkMatch.Instance?.RequestLeave();
            await Task.Delay(300);
            await ReturnToRoomAsync("Bạn đã rời trận.");
        }
        /// <summary>Return to mode selection.</summary>
        public Task ReturnToModeSelectionAsync() => ReturnToLobbySceneAsync("ModeSelection");
        /// <summary>Return to the from result to menu.</summary>
        internal Task ReturnFromResultToMenuAsync() => ReturnToLobbySceneAsync("Menu");
        /// <summary>Return to the to lobby scene.</summary>
        Task ReturnToLobbySceneAsync(string scene) => navigation.ReturnAsync(CancelLocal, CancelSearchAsync, LeaveMatchAsync, LeaveRoomAsync, () =>
        {
            OpenDefaultRoomOnLoad = false;
            SetState(FlowState.Menu, "Đã rời phòng.");
            SceneManager.LoadScene(scene);
        });
        /// <summary>Sign out of the active account through the current scene's session flow.</summary>
        public async Task SignOutFromLobbyAsync()
        {
            await CancelSearchAsync();
            await LeaveRoomAsync();
            SetState(FlowState.Menu, "Đã đăng xuất.");
        }
        /// <summary>Disconnect the expired session.</summary>
        public async Task DisconnectExpiredSessionAsync()
        {
            closing = true;
            try
            {
                CancelLocal();
                SetState(FlowState.Menu, "Phiên đăng nhập đã kết thúc.");
                await LeaveMatchAsync();
                await StopBrowser();
                await LeaveAttachedRoomAsync();
            }
            finally { closing = false; }
        }
    }
}
