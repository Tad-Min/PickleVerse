// Mục đích tệp: thành phần Photon Session.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Newtonsoft.Json;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    sealed class PhotonJoinException : InvalidOperationException
    {
        /// <summary>Create the Photon join exception from the supplied reason.</summary>
        public PhotonJoinException(ShutdownReason reason) : base(MessageFor(reason)) => Reason = reason;
        public ShutdownReason Reason { get; }
        public bool CanRetryRoom => Reason is ShutdownReason.GameClosed or ShutdownReason.GameIsFull or ShutdownReason.GameNotFound;

        /// <summary>Compute the message for the supplied reason.</summary>
        static string MessageFor(ShutdownReason reason) => reason switch
        {
            ShutdownReason.GameNotFound => "Không tìm thấy phòng Photon. Hãy kiểm tra mã phòng hoặc xin lời mời mới.",
            ShutdownReason.GameClosed => "Phòng đang tìm trận hoặc đang thi đấu. Hãy thử lại khi chủ phòng quay về phòng chờ.",
            ShutdownReason.GameIsFull => "Phòng đã đủ người. Hãy chọn phòng khác hoặc chờ có chỗ trống.",
            ShutdownReason.MaxCcuReached => "Photon đang đạt giới hạn người chơi kết nối. Vui lòng thử lại sau.",
            ShutdownReason.IncompatibleConfiguration => "Cấu hình Photon của hai máy không tương thích. Hãy kiểm tra bản game đang dùng.",
            ShutdownReason.InvalidRegion => "Vùng Photon của phòng hiện không khả dụng. Hãy nhờ chủ phòng tạo phòng mới.",
            ShutdownReason.PhotonCloudTimeout or ShutdownReason.ConnectionTimeout => "Quá thời gian kết nối phòng Photon. Vui lòng thử lại.",
            _ => "Không vào được phòng Photon (" + reason + "). Vui lòng thử lại."
        };
    }

    [Serializable]
    public sealed class PhotonMessage { public uint target; public string kind, payload; }
    public interface IPhotonMessageTarget { /* Receive the Photon message. */ void ReceivePhotonMessage(PlayerRef source, string kind, string payload); }
    [Serializable]
    public sealed class PhotonSeat
    {
        public RoomMember member;
        public int peer;
        public ReadyDecision decision;
    }
    public sealed class RoomPositionSwap
    {
        public string id, requesterId, targetId;
        public int expiresAtTick;
    }
    public enum RoomPositionSwapStatus { Accepted, Declined, Expired, Cancelled, Busy, Unavailable }
    public sealed class RoomPositionSwapResult
    {
        public string id;
        public RoomPositionSwapStatus status;
    }
    [Serializable]
    public sealed class PhotonRoomData
    {
        public bool party, custom, night;
        public PlayMode mode;
        public CourtVenue venue;
        public string matchId = "", matchSession = "", phase = "idle", notice = "";
        public int expectedPlayers;
        public MatchRoster assignment;
        public int authority, revision;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int positionEpoch;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public RoomPositionSwap positionSwap;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, RoomPositionSwapResult> positionSwapResults;
        public List<PhotonSeat> seats = new List<PhotonSeat>();
        /// <summary>Create the match roster for Photon room data.</summary>
        public MatchRoster Roster(string region) => new MatchRoster { matchId = matchId, mode = mode, custom = custom, night = night, venue = venue, region = region, members = seats.Select(s => s.member).ToList() };
    }
    public sealed partial class PhotonSession
    {
        static readonly Dictionary<NetworkRunner, PhotonSession> sessions = new Dictionary<NetworkRunner, PhotonSession>();
        public NetworkRunner Runner { get; private set; }
        public PhotonCallbacks Callbacks { get; private set; }
        public PhotonRoomState Lobby { get; private set; }
        public PhotonCommandChannel Channel { get; private set; }
        /// <summary>Attach the Photon command channel used to route reliable room messages.</summary>
        public void BindChannel(PhotonCommandChannel channel)
        {
            Channel = channel;
        }
        string sessionName = "", sessionRegion = "";
        Task leaving;
        public string Id => Runner && Runner.IsRunning ? Runner.SessionInfo.Name : sessionName;
        public string Region => Runner && Runner.IsRunning ? Runner.SessionInfo.Region : sessionRegion;
        public string Code => Id;
        public bool IsHost => Runner && Runner.IsRunning && (Runner.IsSharedModeMasterClient || Runner.IsServer);
        /// <summary>The player who owns the room, or null while the room is not ready.</summary>
        public string HostPlayerId => Runner && Runner.IsRunning && Lobby && Lobby.Object && Lobby.Object.IsValid && Lobby.Object.StateAuthority.IsRealPlayer
            ? Runner.GetPlayerUserId(Lobby.Object.StateAuthority) : null;
        public int PlayerCount => Data.seats.Count;
        public PhotonRoomData Data => Lobby && Lobby.Object && Lobby.Object.IsValid ? Lobby.Data : dedicatedData ?? new PhotonRoomData();
        public bool Closing { get; private set; }
        public event Action Changed;
        public event Action<NetworkRunner, PlayerRef> PeerJoined, PeerLeft;
        public event Action<ShutdownReason> Stopped;
        public event Action<NetworkRunner> SceneStarted, SceneDone;
        public string Rejected { get; private set; }
        public string LastMessage { get; private set; }
        public readonly List<string> MessageTrace = new List<string>();
        /// <summary>Find the runner.</summary>
        public static PhotonSession Find(NetworkRunner runner) => runner && sessions.TryGetValue(runner, out var session) ? session : null;
        /// <summary>Reset the Photon session state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            sessions.Clear();
        }
        /// <summary>Create the label.</summary>
        public static PhotonSession Create(string label)
        {
            var go = new GameObject(label);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var session = new PhotonSession { Runner = go.AddComponent<NetworkRunner>(), Callbacks = go.AddComponent<PhotonCallbacks>() };
            sessions.Add(session.Runner, session);
            session.Runner.AddCallbacks(session.Callbacks);
            session.Callbacks.Joined = (r, p) => session.PeerJoined?.Invoke(r, p);
            session.Callbacks.Left = (r, p) =>
            {
                session.PeerLeft?.Invoke(r, p);
                if (session.Lobby)
                    session.Lobby.PlayerGone(p);
            };
            session.Callbacks.Stopped = (r, reason) =>
            {
                if (!session.Closing)
                    session.Stopped?.Invoke(reason);
            };
            session.Callbacks.SceneStarted = r => session.SceneStarted?.Invoke(r);
            session.Callbacks.SceneDone = r => session.SceneDone?.Invoke(r);
            return session;
        }
        /// <summary>Send the destination.</summary>
        public void Send(PlayerRef destination, NetworkObject target, string kind, object payload)
        {
            var message = new PhotonMessage { target = target.Id.Raw, kind = kind, payload = JsonConvert.SerializeObject(payload) };
            if (IsDedicated) { SendDedicated(destination, message); return; }
            if (MessageTrace.Count < 12)
                MessageTrace.Add("send " + kind + " to " + destination.RawEncoded + " object " + target.Id.Raw);
            if (JsonConvert.SerializeObject(message).Length > 3500)
                throw new InvalidOperationException("Lệnh mạng vượt giới hạn.");
            if (destination == Runner.LocalPlayer)
                Deliver(Runner.LocalPlayer, message);
            else Channel.Enqueue(destination, message);
        }
        /// <summary>Dispatch a decoded session message to the registered recipient.</summary>
        public bool Deliver(PlayerRef source, PhotonMessage message)
        {
            if (Closing || !Runner || !Runner.IsRunning)
                return false;
            try
            {
                LastMessage = message?.kind + " from " + source.RawEncoded;
                if (MessageTrace.Count < 12)
                    MessageTrace.Add(LastMessage + " object " + message?.target);
                if (message == null || message.kind == null || message.kind.Length > 40 || message.payload == null)
                    return true;
                if (!Runner.TryFindObject(new NetworkId { Raw = message.target }, out var target))
                    return false;
                foreach (var component in target.GetComponents<MonoBehaviour>())
                    if (component is IPhotonMessageTarget receiver)
                        receiver.ReceivePhotonMessage(source, message.kind, message.payload);
                return true;
            }
            catch (JsonException)
            {
                Debug.LogWarning("Bỏ qua lệnh Photon không hợp lệ.");
                return true;
            }
        }
        /// <summary>Bind the lobby.</summary>
        public static void Bind(PhotonRoomState lobby)
        {
            var session = Find(lobby.Runner);
            if (session == null)
                return;
            session.Lobby = lobby;
            session.Notify();
        }
        /// <summary>Notify the Photon session.</summary>
        public void Notify()
        {
            Changed?.Invoke();
        }
        /// <summary>Reject the peer.</summary>
        public void Reject(int peer, string reason)
        {
            if (Runner && Runner.LocalPlayer.RawEncoded == peer)
            {
                Rejected = reason;
                Notify();
            }
        }
        /// <summary>Return the settings for Photon session.</summary>
        public static FusionAppSettings Settings(string region)
        {
            var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            // Do not let older index-based clients join path-based scene sessions.
            settings.AppVersion += ".protocol-" + Services.MultiplayerSceneConfiguration.ProtocolVersion;
            if (!string.IsNullOrEmpty(region))
                settings.FixedRegion = region;
            return settings;
        }
        /// <summary>Return the initial scene for Photon session.</summary>
        static NetworkSceneInfo InitialScene()
        {
            int index = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(Services.MultiplayerSceneConfiguration.LobbyPath);
            if (index < 0)
                throw new InvalidOperationException("Thiếu PhotonLobby trong danh sách build.");
            var scene = new NetworkSceneInfo();
            scene.AddSceneRef(SceneRef.FromPath(Services.MultiplayerSceneConfiguration.LobbyPath), UnityEngine.SceneManagement.LoadSceneMode.Additive);
            return scene;
        }
        /// <summary>Create the Photon session with its configuration, initial scene, and selected host mode.</summary>
        public async Task StartAsync(string name, string playerId, string region, PhotonRoomData initial, GameObject statePrefab)
        {
            var sceneManager = Runner.gameObject.AddComponent<PhotonSceneManager>();
            var result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                  Config = ConfigForSession(false),
                SessionName = name,
                PlayerCount = initial.party ? (initial.custom ? 2 * (int)initial.mode : 2) : 2 * (int)initial.mode,
                IsVisible = false,
                CustomLobbyName = "pickleverse-online",
                SceneManager = sceneManager,
                Scene = InitialScene(),
                AuthValues = new Photon.Realtime.AuthenticationValues(playerId),
                CustomPhotonAppSettings = Settings(region),
                SessionProperties = new Dictionary<string, SessionProperty>{{"kind", initial.party?0:initial.custom?2:1}, {"mode", (int)initial.mode}, {"protocol", (int)Services.MultiplayerSceneConfiguration.ProtocolVersion}, {"stage", 0}, {"fit1", true}, {"fit2", true},
                    {"elo", Progression.ProgressionRuntime.Instance.Player.elo}, {"losses", Progression.ProgressionRuntime.Instance.Player.rankLossStreak}, {"expanded", false}}
            });
            if (!result.Ok)
                throw new InvalidOperationException("Không kết nối được Photon. Vui lòng kiểm tra mạng và thử lại.");
            sessionName = Runner.SessionInfo.Name;
            sessionRegion = Runner.SessionInfo.Region;
            if (Runner.IsSharedModeMasterClient)
            {
                initial.authority = Runner.LocalPlayer.RawEncoded;
                if (string.IsNullOrEmpty(initial.matchId))
                    initial.matchId = Guid.NewGuid().ToString("N");
                await Runner.SpawnAsync(statePrefab, onBeforeSpawned: (r, obj) => obj.GetComponent<PhotonRoomState>().Initialize(initial));
            }
            await WaitAsync(() => Lobby, "Chưa nhận được trạng thái phòng Photon.");
            await CreateChannel();
        }
        /// <summary>Join the requested Photon session and wait for the local runner to connect.</summary>
        public async Task JoinAsync(string name, string playerId, string region, bool party)
        {
            var sceneManager = Runner.gameObject.AddComponent<PhotonSceneManager>();
            var result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                  Config = ConfigForSession(false),
                SessionName = name,
                EnableClientSessionCreation = false,
                CustomLobbyName = "pickleverse-online",
                SceneManager = sceneManager,
                Scene = InitialScene(),
                AuthValues = new Photon.Realtime.AuthenticationValues(playerId),
                CustomPhotonAppSettings = Settings(region)
            });
            if (!result.Ok)
            {
                Debug.LogWarning($"[Photon] Join failed room={name} region={region} reason={result.ShutdownReason}");
                throw new PhotonJoinException(result.ShutdownReason);
            }
            sessionName = Runner.SessionInfo.Name;
            sessionRegion = Runner.SessionInfo.Region;
            await WaitAsync(() => Lobby, "Chưa nhận được trạng thái phòng Photon.");
            await CreateChannel();
        }
        /// <summary>Create the channel.</summary>
        async Task CreateChannel()
        {
            var prefab = Resources.Load<GameObject>("Photon/Command Channel");
            if (!prefab)
                throw new InvalidOperationException("Thiếu prefab kênh lệnh Photon.");
            await Runner.SpawnAsync(prefab);
            await WaitAsync(() => Channel, "Chưa tạo được kênh lệnh Photon.");
        }
        /// <summary>Reserve the members.</summary>
        public async Task ReserveAsync(List<RoomMember> members)
        {
            Rejected = null;
            string reservation = JsonConvert.SerializeObject(members);
            string id = Runner.GetPlayerUserId(Runner.LocalPlayer);
            var sentTo = PlayerRef.None;
            await WaitAsync(() =>
            {
                if (Rejected != null)
                    return true;
                if (!Runner || !Runner.IsRunning || !Lobby || !Lobby.Object || !Lobby.Object.IsValid)
                    throw new InvalidOperationException("Phòng Photon đã ngắt kết nối.");
                if (Data.seats.Any(s => s.member.id == id && s.peer == Runner.LocalPlayer.RawEncoded))
                    return true;
                var authority = Lobby.Object.StateAuthority;
                if (authority != PlayerRef.None && authority != sentTo)
                {
                    sentTo = authority;
                    Lobby.Reserve(reservation);
                }
                return false;
            }, "Phòng chưa xác nhận chỗ của bạn.");
            if (Rejected != null)
                throw new InvalidOperationException(Rejected);
        }
        /// <summary>Wait for the condition.</summary>
        public static async Task WaitAsync(Func<bool> condition, string message, double seconds = 15, System.Threading.CancellationToken cancellation = default)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartupAsDouble >= until)
                    throw new TimeoutException(message);
                await Task.Delay(50, cancellation);
            }
        }
        /// <summary>Leave the Photon session and complete the runner cleanup.</summary>
        public Task LeaveAsync() => leaving ?? (leaving = LeaveCoreAsync());
        /// <summary>Shut down the runner, detach the session callbacks, and release the Unity session objects.</summary>
        async Task LeaveCoreAsync()
        {
            Closing = true;
            var runner = Runner;
            try
            {
                if (runner)
                    await runner.Shutdown();
            }
            finally
            {
                if (!ReferenceEquals(runner, null))
                    sessions.Remove(runner);
                if (runner)
                    UnityEngine.Object.Destroy(runner.gameObject);
                Lobby = null;
            }
        }
    }
}
