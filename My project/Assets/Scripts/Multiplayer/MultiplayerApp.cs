// Mục đích tệp: thành phần nhiều người chơi App.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Fusion;
using PickleVerse.Multiplayer.Services;
using PickleVerse.Progression;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public sealed partial class MultiplayerApp : MonoBehaviour, IRoomBackend, IMatchmakingBackend
    {
        public static MultiplayerApp Instance { get; private set; }
        public static bool OpenDefaultRoomOnLoad;
        public MultiplayerSettings Settings { get; private set; }
        public FlowState State { get; private set; } = FlowState.Menu;
        public PlayMode Mode { get; private set; } = PlayMode.Singles;
        public string Notice { get; private set; } = "Đăng nhập để chơi trực tuyến.";
        public string DisplayName { get => identity.DisplayName; set => identity.DisplayName = value; }
        // Read the menu choice at the time a room is joined, so a change in the lobby is not lost.
        public string Gender => PickleVerse.LocalMatch.ActorCharacter.LocalPlayerIsMale ? "Male" : "Female";
        public string PlayerId => identity.PlayerId;
        public string ActiveProfile => identity.Profile;
        public string RoomCode => Room?.Code ?? "";
        public string RoomSceneName { get; set; } = "PlayMultiplayer";
        public IPlayerIdentityService IdentityService => identity;
        public IRoomService RoomService { get; private set; }
        public IMatchmakingService MatchmakingService { get; private set; }
        readonly IPlayerIdentityService identity = new PlayerIdentityService();
        public PhotonSession Room { get; private set; }
        public PhotonSession Match { get; private set; }
        public NetworkRunner Network => Match?.Runner;
        public MatchRoster Roster { get; private set; }
        public bool Custom => Room?.Data.custom ?? false;
        public bool CustomStartBlocked => Custom && (Room.Data.phase != "idle" || Room.Data.positionSwap != null);
        public bool IsCaptain => Room == null || Room.IsHost;
        public bool CanChangeLocalProfile => Room == null && Match == null && !Searching && State != FlowState.InMatch && State != FlowState.Reconnecting;
        public bool Busy { get; private set; }
        public bool Searching => State == FlowState.Delay || State == FlowState.Searching || State == FlowState.Connecting;
        public string Elapsed => clock.Display(Time.realtimeSinceStartupAsDouble);
        public event Action Changed;
        public event Action<ulong> PeerConnected;
        readonly Dictionary<ulong, string> clientIdentities = new Dictionary<ulong, string>();
        public IReadOnlyDictionary<ulong, string> ClientIdentities { get; private set; }
        /// <summary>Remove the client identity.</summary>
        internal void RemoveClientIdentity(ulong client) => clientIdentities.Remove(client);
        readonly SearchClock clock = new SearchClock();
        readonly ModeNavigationGuard navigation = new ModeNavigationGuard();
        readonly RoomOperationGate roomOperations = new RoomOperationGate();
        int operation;
        bool working, closing, quitting, courtLoading, savingReady, reconnecting, joining;
        double searchBegan, connectingUntil;
        GameObject StatePrefab => Resources.Load<GameObject>("Photon/Session State");
        /// <summary>Find or create the persistent multiplayer application component.</summary>
        public static MultiplayerApp Ensure()
        {
            if (!Instance)
                new GameObject("Photon Multiplayer").AddComponent<MultiplayerApp>();
            return Instance;
        }
        /// <summary>Initialize the multiplayer singleton, settings, and match-ready overlay for this application.</summary>
        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ClientIdentities = new ReadOnlyDictionary<ulong, string>(clientIdentities);
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            Settings = Resources.Load<MultiplayerSettings>("MultiplayerSettings");
            RoomService = new RoomService(this, identity);
            MatchmakingService = new MatchmakingService(this);
            if (!Application.isBatchMode && !GetComponent<MatchReadyOverlay>())
                gameObject.AddComponent<MatchReadyOverlay>();
        }
        /// <summary>Initialize the profile.</summary>
        public async Task InitializeAsync(string profile)
        {
            if (!Settings || !StatePrefab)
                throw new InvalidOperationException("Thiếu cấu hình Photon.");
            await identity.InitializeAsync(profile, Settings.environment);
            MultiplayerSceneConfiguration.Validate();
        }
        /// <summary>Require membership before entering a paid online activity.</summary>
        static void RequirePaidPlay()
        {
            if (ProgressionRuntime.Instance?.HasMembership != true)
                throw new InvalidOperationException(ProgressionRuntime.MembershipRequiredMessage);
        }
#if !UNITY_SERVER
        /// <summary>Advance the active search or ready check and send match heartbeats when due.</summary>
        async void Update()
        {
            if (quitting || closing || navigation.Leaving)
                return;
            TickOnlineHeartbeat();
            // The captain may start searching before JoinRoomAsync has subscribed to the
            // party's Changed event. Reconcile that initial state on the next frame too.
            if (Room != null && !Custom && !IsCaptain && Room.Data.phase == "searching" && State == FlowState.WaitingRoom && !startingSearch && !working)
                await Safe(BeginQueueAsync(false));
            if (InSearchQueue && !working && !startingSearch && clock.Running &&
                (Mode == PlayMode.Doubles || clock.CanSubmit(Time.realtimeSinceStartupAsDouble)))
                await Safe(SearchStepAsync(operation));
            if (State == FlowState.Connecting && !working && !courtLoading)
            {
                if (stagingRequest != null && !savingReady && Time.realtimeSinceStartupAsDouble >= nextReadyPoll)
                    await AdvanceOfferAsync();
                else if (stagingRequest == null && Match != null && Time.realtimeSinceStartupAsDouble > connectingUntil)
                    await Safe(ReturnToRoomAsync("Không đủ người kết nối để xác nhận trận."));
            }
            if (courtLoading && State == FlowState.Connecting && Time.realtimeSinceStartupAsDouble > connectingUntil)
                await Safe(ReturnToRoomAsync("Hết thời gian tải sân hoặc chờ người chơi. Hãy tìm trận lại."));
            if (Match != null && Match.Data.phase == "interrupted" && State == FlowState.InMatch)
                await Safe(ReturnToRoomAsync(Match.Data.notice));
        }
#endif
        /// <summary>Set the notice.</summary>
        public void SetNotice(string text)
        {
            Notice = text;
            Changed?.Invoke();
        }
        /// <summary>Set the state.</summary>
        void SetState(FlowState state, string text)
        {
            if (state != FlowState.Results)
            {
                CloseOutcome();
                if (ResultScreen)
                {
                    ResultScreen.Close();
                    ResultScreen = null;
                }
            }
            State = state;
            SetNotice(text);
        }
        /// <summary>Execute the action.</summary>
        public async Task ExecuteAsync(Func<Task> action)
        {
            if (Busy)
                return;
            Busy = true;
            Changed?.Invoke();
            try
            {
                await action();
            }
            catch (Exception error)
            {
                SetNotice(error.Message);
            }
            finally
            {
                Busy = false;
                Changed?.Invoke();
            }
        }
        /// <summary>Await an operation and surface any error through the app notice while it remains active.</summary>
        async Task Safe(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception error)
            {
                if (!quitting)
                    SetNotice(error.Message);
            }
        }
        /// <summary>Begin cleanup of the active multiplayer sessions before the application exits.</summary>
        async void OnApplicationQuit()
        {
            quitting = true;
            CancelLocal();
            await Safe(LeaveMatchAsync());
            await Safe(LeaveRoomAsync());
            await Safe(StopBrowser());
        }
        /// <summary>Clear the active multiplayer singleton and cancel its external loading overlay on destruction.</summary>
        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                PickleVerse.Settings.SceneLoading.CancelExternal();
            }
        }
    }
    public static class PlayerSignOut
    {
        /// <summary>Create the player sign out from lobby.</summary>
        public static async Task FromLobbyAsync()
        {
            var app = MultiplayerApp.Instance;
            if (app && (app.State == FlowState.InMatch || app.State == FlowState.Reconnecting))
                throw new InvalidOperationException("Rời trận trước khi đăng xuất.");
            if (app) await app.SignOutFromLobbyAsync();
            await PickleVerse.Services.AccountRuntime.Ensure().Account.LogoutAsync();
            Time.timeScale = 1;
        }
    }
}
