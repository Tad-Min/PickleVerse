// Mục đích tệp: đọc, cập nhật và đồng bộ trạng thái tiến trình cùng phần thưởng.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
using PickleVerse.Services;
using UnityEngine;

namespace PickleVerse.Progression
{
    /// <summary>In-memory view of server-owned game state. No local player saves.</summary>
    public sealed partial class ProgressionRuntime : MonoBehaviour
    {
        static ProgressionRuntime instance;
        static bool shuttingDown;
        AccountService account;
        PlayerProfile player = Empty();
        ProgressionConfig rules;
        Task loading = Task.CompletedTask;
        int loadedSession = -1;
        public OnlineGameSnapshot Snapshot { get; private set; }
        public bool Ready => Snapshot != null && (IsOffline || account != null && account.IsSignedIn && !account.IsRestricted && loadedSession == account.SessionVersion);
        public string Error { get; private set; }
        public static ProgressionRuntime Instance
        {
            get
            {
#if UNITY_SERVER
                return null;
#else
                if (!Application.isPlaying || shuttingDown)
                    return null;
                if (!instance)
                    new GameObject("Online Player Profile").AddComponent<ProgressionRuntime>();
                return instance;
#endif
            }
        }
        public static bool Exists => !shuttingDown && instance && instance.player != null;
        public PlayerProfile Player => player;
        public bool Online => !IsOffline;
        public bool IsAuthenticated => Ready && !IsOffline && account != null && account.IsSignedIn;
        public ProgressionEngine Engine { get; private set; }
        public IUtcClock UtcClock { get; set; } = new SystemUtcClock();
        public static bool DeveloperControls => false;
        public static event Action Changed;
        public static event Action Quitting;
        /// <summary>Create the initial progression state used before a player snapshot has loaded.</summary>
        static PlayerProfile Empty() => new PlayerProfile { id = "", playerName = "Chưa đăng nhập" };
        /// <summary>Reset the progression runtime state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            instance = null;
            shuttingDown = false;
            Changed = null;
            MembershipChanged = null;
            Quitting = null;
        }
        /// <summary>Start the progression runtime.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
#if !UNITY_SERVER
            var runtime = Instance;
#endif
        }
        /// <summary>Initialize the persistent progression runtime and subscribe to account state changes.</summary>
        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            rules = ScriptableObject.CreateInstance<ProgressionConfig>();
            rules.definitions.Clear();
            Engine = new ProgressionEngine(rules);
            account = AccountRuntime.Ensure().Account;
            account.Changed += OnAccountChanged;
            OnAccountChanged();
        }
        /// <summary>Handle the account changed callback and close the offline store.</summary>
        void OnAccountChanged()
        {
            RememberOfflineRestriction();
            if (!account.IsSignedIn || account.IsRestricted || loadedSession != account.SessionVersion)
            {
                CloseOfflineStore();
                IsOffline = false;
                player = Empty();
                Snapshot = null;
                loadedSession = -1;
                Error = null;
            }
            Changed?.Invoke();
            if (account.IsSignedIn && !account.IsRestricted)
                loading = LoadSafelyAsync();
        }
        /// <summary>Load the safely.</summary>
        async Task LoadSafelyAsync()
        {
            int version = account.SessionVersion;
            try
            {
                await ReloadAsync();
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                if (version != account.SessionVersion || !this)
                    return;
                if (CanUseOffline(error) && TryEnterOffline()) return;
                Error = error.Message;
                Changed?.Invoke();
            }
        }
        /// <summary>Ensure the ready is initialized for use.</summary>
        public async Task EnsureReadyAsync()
        {
            await loading;
            if (!Ready)
                await ReloadAsync();
        }
        /// <summary>Reload the progression runtime.</summary>
        public Task ReloadAsync() => ReloadAsync(default);

        /// <summary>Reload the cancellation.</summary>
        public async Task ReloadAsync(System.Threading.CancellationToken cancellation)
        {
            if (account.IsRestricted) throw new PickleVerse.Services.Api.ApiException(403, "Tài khoản đang bị hạn chế. Hãy xem quyết định hoặc gửi khiếu nại.", "account_restricted");
            var state = await account.SendAuthorizedAsync<OnlineGameSnapshot>("GET", "api/Game/state", cancellation: cancellation);
            ApplySnapshot(state);
        }
        /// <summary>Replace the local player and inventory view with the latest server snapshot.</summary>
        void ApplySnapshot(OnlineGameSnapshot state)
        {
            if (!this || !account.IsSignedIn)
                return;
            if (state?.player == null || state.catalog?.definitions == null || state.catalog.lessons == null
                || state.catalog.cosmetics == null || state.inventory?.owned == null || state.tutorial == null
                || state.catalog.matchmaking == null || state.catalog.onlineMatch == null
                || state.catalog.matchmaking.botFallbackSeconds <= 0 || state.catalog.matchmaking.readyConfirmationSeconds <= 0
                || state.catalog.onlineMatch.heartbeatSeconds <= 0
                || state.catalog.onlineMatch.disconnectTimeoutSeconds <= state.catalog.onlineMatch.heartbeatSeconds
                || state.player.id != account.Profile.UserId.ToString("N"))
                throw new InvalidOperationException("Dữ liệu trò chơi từ máy chủ chưa đầy đủ.");
            if (Ready && state.revision < Snapshot.revision)
                return;
            IsOffline = false;
            ProgressionEngine.NormalizeExperience(state.player);
            CacheConfirmed(state);
            if (offlineStore != null && offlineStore.PendingCount > 0) state = offlineStore.Project();
            state = PrepareActiveLesson(state);
            TrainingCurriculum.Configure(state.catalog.lessons);
            rules.lossXp = state.catalog.lossXp;
            rules.dailyBonus = state.catalog.dailyBonus;
            rules.weeklyBonus = state.catalog.weeklyBonus;
            rules.definitions = state.catalog.definitions;
            player = state.player;
            Snapshot = state;
            loadedSession = account.SessionVersion;
            Error = null;
            Changed?.Invoke();
        }
        /// <summary>Submit a game command with the active session and apply the returned snapshot.</summary>
        public async Task<OnlineGameSnapshot> CommandAsync(string action, object request)
        {
            await EnsureReadyAsync();
            if (IsOffline) throw new InvalidOperationException("Chức năng này cần kết nối mạng. Hãy đăng nhập để đồng bộ.");
            var state = await account.SendAuthorizedAsync<OnlineGameSnapshot>("POST", "api/Game/" + action, request);
            ApplySnapshot(state);
            return state;
        }
        /// <summary>Claim the progression runtime.</summary>
        public Task ClaimAsync(string id) => CommandAsync("claim", new { RequestId = Guid.NewGuid().ToString("N"), Code = id });
        /// <summary>Start the training.</summary>
        public Task<OnlineGameSnapshot> StartTrainingAsync(string id, bool retry) => StartTrainingResilient(id, retry);
        /// <summary>Save the training.</summary>
        public Task<OnlineGameSnapshot> SaveTrainingAsync(TrainingAttempt attempt, bool completed, string requestId) =>
            SaveTrainingResilient(attempt, completed, requestId);
        /// <summary>Start the bot.</summary>
        public Task<OnlineGameSnapshot> StartBotAsync(MatchKind kind, string requestId, int difficulty) =>
            CommandAsync("match/bot/start", new { RequestId = requestId, Kind = kind, Difficulty = difficulty });
        /// <summary>Finish the bot.</summary>
        public Task<OnlineGameSnapshot> FinishBotAsync(MatchResult result, string requestId) =>
            CommandAsync("match/bot/complete", new { RequestId = requestId, Result = result });
        /// <summary>Set the tutorial.</summary>
        public Task<OnlineGameSnapshot> SetTutorialAsync(string key, string requestId) => key == "completed"
            ? SaveBasicResilient(OfflineCommandKind.TutorialCompleted, requestId) : key == "skipped"
            ? SaveBasicResilient(OfflineCommandKind.TutorialSkipped, requestId) : throw new ArgumentException("Trạng thái hướng dẫn không hợp lệ.", nameof(key));
        /// <summary>Refresh the periods.</summary>
        public async void RefreshPeriods()
        {
            try
            {
                if (Ready)
                    await ReloadAsync();
            }
            catch (Exception error)
            {
                Error = error.Message;
                Changed?.Invoke();
            }
        }
        // Unported callers cannot award or mutate server-owned state locally.
        /// <summary>Claim the progression runtime.</summary>
        public bool Claim(string id) => false;
        /// <summary>Apply the match result.</summary>
        public bool Apply(MatchResult result) => false;
        /// <summary>Provide the begin match hook without additional work in this progression runtime.</summary>
        public void BeginMatch(MatchResult match) { }
        /// <summary>Set the name.</summary>
        public void SetName(string name) => throw new InvalidOperationException("Hãy cập nhật tên trong mục Tài khoản.");
        /// <summary>Reject direct local editing of progression, which is managed by the backend.</summary>
        public void EditLocalPlayer(string name, int elo, long tokenpad, long eliteToken) => throw new InvalidOperationException("Hồ sơ chỉ được cập nhật qua máy chủ.");
        /// <summary>Switch the player.</summary>
        public void SwitchPlayer(string id, string name) => throw new InvalidOperationException("Hãy đăng xuất và đăng nhập tài khoản khác.");
        /// <summary>Update the wallet.</summary>
        public void UpdateWallet(Action<PlayerProfile> mutation) => throw new InvalidOperationException("Cửa hàng chưa sẵn sàng.");
        /// <summary>Provide the save hook without additional work in this progression runtime.</summary>
        public void Save() { }
        /// <summary>Advance offline synchronization, refresh membership state, and track active play time.</summary>
        void Update()
        {
            TickOfflineSync();
            TickMembership();
            if (Ready && AppActivityRuntime.Instance)
                player.activeSeconds = Math.Max(player.activeSeconds, AppActivityRuntime.Instance.Seconds);
        }
        /// <summary>Finalize the progression runtime before the application exits and update the shutting down.</summary>
        void OnApplicationQuit()
        {
            Quitting?.Invoke();
            shuttingDown = true;
        }
        /// <summary>Close the offline store, detach account notifications, and release progression runtime state.</summary>
        void OnDestroy()
        {
            if (instance != this)
                return;
            if (account != null)
                account.Changed -= OnAccountChanged;
            CloseOfflineStore();
            if (rules)
                Destroy(rules);
            instance = null;
            shuttingDown = true;
        }
        /// <summary>Format the accumulated play time for display in the progression menu.</summary>
        public static string FormatTime(double seconds)
        {
            var span = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}";
        }
    }
    public static class RankedBotLaunch
    {
        public static bool Active { get; private set; }
        public static int OpponentElo { get; private set; }
        /// <summary>Prepare the player.</summary>
        public static void Prepare(PlayerProfile player)
        {
            Active = true;
            OpponentElo = EloPolicy.BotElo(player.elo, player.rankLossStreak);
        }
        /// <summary>Clear the ranked bot launch state.</summary>
        public static void Clear()
        {
            Active = false;
        }
        /// <summary>Reset the ranked bot launch state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Clear();
        }
    }
}
