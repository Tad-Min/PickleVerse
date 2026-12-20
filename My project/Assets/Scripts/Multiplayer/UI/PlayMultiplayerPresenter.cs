// Mục đích tệp: màn phòng chờ: đấu đơn, đấu đôi và phòng riêng.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Giao diện dựng sẵn trong Prefabs/UI/Room Panel.prefab; mã ở đây đổ dữ liệu và nhận thao tác.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Multiplayer.Services;
using PickleVerse.Progression;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Multiplayer.UI
{
    /// <summary>Shows the room the player is in. All room operations go through the services.</summary>
    public sealed partial class PlayMultiplayerPresenter : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the Room Panel prefab.")]
        public RectTransform safeArea;
        public Sprite malePortrait, femalePortrait;

        static readonly string[] Stages = { "Solo", "Duo", "Duel", "Squad" };
        const int CodeLength = 8;
        /// <summary>The named pieces of the panel.</summary>
        public UiParts Panel => panel ? panel : panel = safeArea.GetComponent<UiParts>();
        /// <summary>True while the room can accept friends: a doubles or private room with a code and no pending operation.</summary>
        public bool CanInviteFriends { get; private set; }
        /// <summary>True in the queue for one, which has no room to invite anyone into.</summary>
        public bool IsSolo => state == null || !state.Custom && state.Mode == PlayMode.Singles;
        public bool IsInitializing => initializing;
        UiParts panel;
        TMP_InputField joinCode;
        LobbyFriendsSidebar friends;
        RoomLaunchAction launchAction;
        string launchCode, launchRegion;
        bool initializing, returningToModes;
        float nextClockUpdate;
        IRoomService rooms;
        IMatchmakingService matchmaking;
        IMultiplayerState state;

        async void Start()
        {
            var app = MultiplayerApp.Ensure();
            app.RoomSceneName = gameObject.scene.name;
            Bind(app.RoomService, app.MatchmakingService);
            launchAction = RoomLaunchRequest.Consume(out launchCode, out launchRegion);
            if (!Environment.GetCommandLineArgs().Contains("-pkvCase"))
                await InitializeRoom();
            if (this)
                Refresh();
        }
        void Bind(IRoomService roomService, IMatchmakingService matchmakingService)
        {
            rooms = roomService;
            matchmaking = matchmakingService;
            state = rooms.State;
            state.Changed += Refresh;
            friends = GetComponentInChildren<LobbyFriendsSidebar>(true);
            joinCode = Panel.Get<TMP_InputField>("Join Code");
            joinCode.onSubmit.AddListener(_ => JoinTypedRoom());
            Panel.Click("Back", Back);
            Panel.Click("Singles Tab", () => Run(rooms.SelectSinglesAsync));
            Panel.Click("Doubles Tab", () => Run(rooms.SelectDoublesAsync));
            Panel.Click("Join", JoinTypedRoom);
            foreach (string play in new[] { "Find", "Cancel Search", "Start" })
                Panel.Click(play, () => Run(PlayAsync));
            foreach (string retry in new[] { "Retry", "Retry Private" })
                Panel.Click(retry, () => Run(InitializeRoom));
            foreach (string code in new[] { "Private Code", "Duo Code" })
                Panel.Part(code).Click("Copy", CopyCode);
            foreach (var button in safeArea.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
        }
        async Task InitializeRoom()
        {
            if (initializing || returningToModes)
                return;
            initializing = true;
            Refresh();
            try
            {
                var localPlayer = ProgressionRuntime.Instance.Player;
                string profile = localPlayer.id;
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-pkvProfile")
                        profile = args[i + 1];
                bool openDefault = MultiplayerApp.OpenDefaultRoomOnLoad;
                MultiplayerApp.OpenDefaultRoomOnLoad = false;
                if (!args.Contains("-pkvCase") && (state.State == FlowState.Menu || openDefault))
                    await rooms.OpenAsync(profile, localPlayer.playerName);
                if (!this || returningToModes || state.State != FlowState.WaitingRoom)
                    return;
                if (launchAction == RoomLaunchAction.CreateSingles || launchAction == RoomLaunchAction.CreateDoubles)
                {
                    var mode = launchAction == RoomLaunchAction.CreateSingles ? PlayMode.Singles : PlayMode.Doubles;
                    await rooms.SelectCustomAsync(mode);
                    if (state.Custom && state.Mode == mode && !string.IsNullOrEmpty(state.RoomCode))
                        launchAction = RoomLaunchAction.None;
                }
                else if (launchAction == RoomLaunchAction.Join)
                {
                    await MultiplayerApp.Instance.ExecuteAsync(() => MultiplayerApp.Instance.JoinRoomAsync(launchCode, launchRegion));
                    if (state.RoomCode == launchCode)
                        launchAction = RoomLaunchAction.None;
                }
            }
            finally
            {
                initializing = false;
                if (this)
                    Refresh();
            }
        }
        void JoinTypedRoom()
        {
            if (joinCode.interactable)
                Run(() => rooms.JoinAsync(joinCode.text));
        }
        void CopyCode()
        {
            GUIUtility.systemCopyBuffer = state.RoomCode;
            MultiplayerApp.Instance.SetNotice("Đã sao chép mã phòng.");
        }
        async void Run(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception e)
            {
                MultiplayerApp.Instance.SetNotice(e.Message);
            }
            if (this)
                Refresh();
        }
        /// <summary>Leave the room and return to the mode list.</summary>
        async void Back()
        {
            if (returningToModes)
                return;
            returningToModes = true;
            Refresh();
            try
            {
                await MultiplayerApp.Instance.ReturnToModeSelectionAsync();
            }
            catch (Exception e)
            {
                MultiplayerApp.Instance.SetNotice("Không thể rời phòng: " + e.Message);
            }
            finally
            {
                if (this)
                {
                    returningToModes = false;
                    Refresh();
                }
            }
        }
        /// <summary>The main button searches, cancels a search or starts a private match, depending on the room.</summary>
        async Task PlayAsync()
        {
            if (state.Searching)
            {
                await matchmaking.CancelAsync();
                return;
            }
            if (!state.Custom)
                await matchmaking.FindAsync();
            else if (RoomViewModel.CanStartCustom(state))
                await rooms.StartCustomAsync();
        }

        void Update()
        {
            UpdatePositionDialog();
            if (state == null || !state.Searching)
                return;
            BounceTrail();
            if (Time.unscaledTime < nextClockUpdate)
                return;
            nextClockUpdate = Time.unscaledTime + .2f;
            ShowClock();
        }
        void ShowClock()
        {
            var parts = state.Elapsed.Split(':');
            Panel.Text("Minutes", parts[0]);
            Panel.Text("Seconds", parts.Length > 1 ? parts[1] : "00");
        }
        /// <summary>The balls beside the clock hop one after another while the search runs.</summary>
        void BounceTrail()
        {
            var trail = Panel.Find("Hop");
            for (int i = 0; i < trail.childCount; i++)
            {
                float phase = Mathf.Repeat(Time.unscaledTime / 1.1f - i * .14f, 1);
                trail.GetChild(i).localScale = Vector3.one * (1 + .4f * Mathf.Sin(Mathf.Clamp01(phase * 2.2f) * Mathf.PI));
            }
        }

        /// <summary>Write the state of the room onto the panel.</summary>
        void Refresh()
        {
            if (state == null || !this)
                return;
            var members = state.Members();
            RefreshPositionDialog(members);
            bool modal = PositionBoard.gameObject.activeSelf;
            bool doubles = state.Mode == PlayMode.Doubles, custom = state.Custom, searching = state.Searching && !custom;
            var session = MultiplayerApp.Instance ? MultiplayerApp.Instance.Room : null;
            bool roomStarting = custom && session != null && session.Data.phase != "idle";
            bool idle = state.State == FlowState.WaitingRoom && !state.Busy && !initializing && !modal && !roomStarting && !returningToModes;
            bool showCode = (doubles || custom) && !string.IsNullOrEmpty(state.RoomCode);
            CanInviteFriends = idle && showCode;

            string size = doubles ? "2V2" : "1V1", stage = custom ? doubles ? "Squad" : "Duel" : doubles ? "Duo" : "Solo";
            Panel.Text("Heading", (custom ? "PHÒNG RIÊNG " : doubles ? "ĐẤU ĐÔI " : "ĐẤU ĐƠN ") + size);
            Panel.Text("Room Info", custom ? $"{members.Count} / {2 * (int)state.Mode} người chơi" : doubles ? "Ghép theo Elo, đội hai người" : "Ghép theo Elo");
            Panel.Show("Queue Tabs", !custom);
            ScreenUiTheme.Selection(Panel.Press("Singles Tab"), !custom && !doubles);
            ScreenUiTheme.Selection(Panel.Press("Doubles Tab"), !custom && doubles);
            Panel.Press("Singles Tab").interactable = Panel.Press("Doubles Tab").interactable = idle;
            Panel.Press("Back").interactable = !returningToModes && !modal;
            ShowCode("Private Code", custom && showCode, modal);
            ShowCode("Duo Code", !custom && showCode && !searching, modal);

            string notice = initializing ? "Đang kết nối dịch vụ phòng…" : PositionSwapNotice ?? state.Notice;
            bool retry = !modal && !initializing && !state.Busy && (state.State == FlowState.Menu || launchAction != RoomLaunchAction.None);
            Panel.Show("Queue", !custom);
            Panel.Show("Idle Bar", !searching);
            Panel.Show("Search Bar", searching);
            Panel.Text("Queue Notice", searching ? "" : notice);
            joinCode.interactable = Panel.Press("Join").interactable = idle;
            Panel.Show("Retry", retry);
            var find = Panel.Press("Find");
            Label(find, RoomViewModel.PlayLabel(state));
            find.interactable = idle && state.IsCaptain;
            if (searching)
            {
                Panel.Show("Clock", MultiplayerApp.Instance == null || MultiplayerApp.Instance.SearchClockVisible);
                ShowClock();
                Panel.Text("Search Title", state.State == FlowState.Connecting ? "ĐANG KẾT NỐI TRẬN ĐẤU" : "ĐANG TÌM ĐỐI THỦ CÙNG TRÌNH ĐỘ");
                Panel.Text("Search Note", string.IsNullOrWhiteSpace(notice) ? "Vùng tìm sẽ nới rộng dần nếu chờ lâu." : notice);
                Panel.Press("Cancel Search").interactable = !returningToModes;
            }
            Panel.Show("Private", custom);
            Panel.Text("Private Notice", notice);
            Panel.Show("Retry Private", retry);
            var start = Panel.Press("Start");
            Label(start, RoomViewModel.PlayLabel(state));
            start.interactable = !returningToModes && !modal && (state.Searching || idle && RoomViewModel.CanStartCustom(state));

            foreach (string name in Stages)
                Panel.Show(name, name == stage);
            var seats = Panel.Part(stage);
            string captain = state.IsCaptain ? state.PlayerId : session?.HostPlayerId;
            if (custom)
                for (int team = 0; team < 2; team++)
                {
                    var side = members.Where(m => m.team == team).ToArray();
                    for (int seat = 0; seat < (int)state.Mode; seat++)
                        Fill(seats.Part("Seat " + (team * (int)state.Mode + seat + 1)), seat < side.Length ? side[seat] : null, captain, idle);
                }
            else
            {
                // The party shows the local player first.
                var party = members.OrderBy(m => m.id == state.PlayerId ? 0 : 1).ToArray();
                for (int seat = 0; seat < (int)state.Mode; seat++)
                    Fill(seats.Part("Seat " + (seat + 1)), seat < party.Length ? party[seat] : null, doubles ? captain : null, idle);
            }
        }
        void ShowCode(string group, bool visible, bool modal)
        {
            Panel.Show(group, visible);
            if (!visible)
                return;
            var code = Panel.Part(group);
            for (int i = 0; i < CodeLength; i++)
            {
                code.Show("Code Card " + (i + 1), i < state.RoomCode.Length);
                code.Text("Code " + (i + 1), i < state.RoomCode.Length ? state.RoomCode[i].ToString() : "");
            }
            code.Press("Copy").interactable = !modal;
        }
        static void Label(Button button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;

        void Fill(UiParts seat, RoomMember member, string captain, bool idle)
        {
            seat.Show("Taken", member != null);
            seat.Show("Empty", member == null);
            if (member == null)
            {
                seat.Click("Invite", friends.FocusSearch).interactable = CanInviteFriends;
                return;
            }
            bool own = member.id == state.PlayerId;
            seat.Text("Name", own ? member.name + " (bạn)" : member.name);
            seat.Show("Portrait", own);
            seat.Show("Avatar", !own);
            if (own)
                seat.Picture("Portrait").sprite = member.gender == "Male" ? malePortrait : femalePortrait;
            else
                seat.Text("Letter", string.IsNullOrWhiteSpace(member.name) ? "P" : member.name.Trim().Substring(0, 1));
            seat.Picture("Rank Ball").color = ScreenUiTheme.RankColor(EloPolicy.Rank(member.elo));
            seat.Text("Elo", $"{member.elo:N0} Elo");
            seat.Show("Host Tape", !string.IsNullOrEmpty(captain) && member.id == captain);
            seat.Show("Kick", state.Custom && state.IsCaptain && !own);
            seat.Click("Kick", () => Run(() => rooms.KickAsync(member.id))).interactable = idle;
            seat.Show("Swap", state.Custom && !own);
            seat.Click("Swap", () => AskForPosition(member.id)).interactable = idle && CanAskForPosition;
        }

        void OnDestroy()
        {
            if (state != null)
                state.Changed -= Refresh;
        }
        void OnDisable() => ResetPositionDialog();
    }
}
