// Mục đích tệp: thành phần Photon Session Dedicated.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using Newtonsoft.Json;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public struct DedicatedInput : INetworkInput
    {
        public Vector2 Movement;
        public NetworkBool Running;
        public uint Sequence;
    }
    public sealed partial class PhotonSession
    {
        PhotonRoomData dedicatedData;
        int reliableSequence;
        public bool IsDedicated => dedicatedData != null;

        /// <summary>Return the dedicated court scene for Photon session.</summary>
        static NetworkSceneInfo DedicatedCourtScene()
        {
            var scenes = new NetworkSceneInfo();
            scenes.AddSceneRef(SceneRef.FromPath(Services.MultiplayerSceneConfiguration.CourtPath), LoadSceneMode.Single);
            return scenes;
        }

        /// <summary>
        /// Start the dedicated server on <paramref name="port"/>. A <paramref name="publicAddress"/> (IPv4 and published
        /// port) is announced to Photon so clients connect directly; without it Fusion discovers the address itself.
        /// </summary>
        public async Task StartDedicatedAsync(string session, string region, MatchRoster roster, ushort port, Func<byte[], bool> admission,
            (string ip, ushort port)? publicAddress = null)
        {
            PrepareDedicated(roster);
            Callbacks.Admission = admission;
            var result = await Runner.StartGame(new StartGameArgs { GameMode = GameMode.Server,
                // Leave transport seats for authenticated takeovers while the previous peers are still connected.
                SessionName = session, PlayerCount = roster.HumanCount * 2, IsVisible = false, Address = NetAddress.Any(port),
                CustomPublicAddress = publicAddress.HasValue ? NetAddress.CreateFromIpPort(publicAddress.Value.ip, publicAddress.Value.port) : (NetAddress?)null,
                Config = ConfigForSession(true),
                CustomPhotonAppSettings = Settings(region), SceneManager = Runner.gameObject.AddComponent<PhotonSceneManager>(), Scene = DedicatedCourtScene() });
            if (!result.Ok) throw new InvalidOperationException("Không khởi động được máy chủ Fusion: " + result.ShutdownReason);
            sessionName = session; sessionRegion = region;
        }
        /// <summary>Join the dedicated.</summary>
        public async Task JoinDedicatedAsync(string session, string region, string player, string token, int authVersion, MatchRoster roster, CancellationToken cancellation = default)
        {
            PrepareDedicated(roster); Runner.ProvideInput = true;
            Callbacks.Input = (runner, input) => input.Set(NetworkPlayer.All.FirstOrDefault(p => p && p.Runner == runner && p.IsLocalHuman)?.CaptureDedicatedInput() ?? default);
            var result = await Runner.StartGame(new StartGameArgs { GameMode = GameMode.Client, SessionName = session,
                EnableClientSessionCreation = false, AuthValues = new Photon.Realtime.AuthenticationValues(DedicatedAdmission.ConnectionIdentity(player, authVersion)),
                ConnectionToken = Convert.FromBase64String(token), CustomPhotonAppSettings = Settings(region),
                Config = ConfigForSession(true), StartGameCancellationToken = cancellation,
                SceneManager = Runner.gameObject.AddComponent<PhotonSceneManager>(), Scene = DedicatedCourtScene() });
            cancellation.ThrowIfCancellationRequested();
            if (!result.Ok) throw new InvalidOperationException("Không kết nối được máy chủ thi đấu. Vui lòng thử lại.");
            sessionName = session; sessionRegion = region;
        }
        /// <summary>Prepare the dedicated.</summary>
        public void PrepareDedicated(MatchRoster roster)
        {
            dedicatedData = new PhotonRoomData { phase = "loading", matchId = roster.matchId, mode = roster.mode,
                custom = roster.custom, night = roster.night, venue = roster.venue, assignment = roster,
                seats = roster.members.Select(m => new PhotonSeat { member = m, decision = ReadyDecision.Accepted }).ToList() };
            Callbacks.Reliable = (source, bytes) =>
            {
                // On a client this callback identifies the receiving player, not the
                // server's state authority (None). Only the server can send this stream
                // to clients. Preserve the actual sender on the server for admission/input checks.
                try { var message = JsonConvert.DeserializeObject<PhotonMessage>(Encoding.UTF8.GetString(bytes)); if (message != null) Deliver(DedicatedMessageSource(Runner.IsServer, source), message); }
                catch (JsonException) { }
            };
        }
        /// <summary>Return the dedicated message source for Photon session.</summary>
        public static PlayerRef DedicatedMessageSource(bool server, PlayerRef callbackPlayer)
            => server ? callbackPlayer : PlayerRef.None;
        /// <summary>Send the dedicated.</summary>
        void SendDedicated(PlayerRef destination, PhotonMessage message)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(message));
            if (bytes.Length > 16384) throw new InvalidOperationException("Lệnh mạng vượt giới hạn.");
            if (Runner.IsServer && destination == PlayerRef.None) { Deliver(PlayerRef.None, message); return; }
            var key = ReliableKey.FromInts(0x504b56, ++reliableSequence);
            if (Runner.IsServer) Runner.SendReliableDataToPlayer(destination, key, bytes);
            else Runner.SendReliableDataToServer(key, bytes);
        }
        /// <summary>Mark the dedicated playing.</summary>
        public void MarkDedicatedPlaying() { if (dedicatedData != null) dedicatedData.phase = "playing"; }
        /// <summary>Build the Photon configuration for the requested session settings.</summary>
        public static NetworkProjectConfig ConfigForSession(bool dedicated)
        {
            var config = NetworkProjectConfig.Deserialize(NetworkProjectConfig.Serialize(NetworkProjectConfig.Global));
            config.PrefabTable = NetworkProjectConfig.Global.PrefabTable;
            if (dedicated)
            {
                config.Simulation.InputDataWordCount = Math.Max(config.Simulation.InputDataWordCount, 8);
                config.InvokeRenderMode = NetworkProjectConfig.InvokeRenderModes.Always;
                config.Simulation.TickRateSelection = DedicatedTickRate;
            }
            return config;
        }
        /// <summary>
        /// Dedicated matches tick and send at 64 Hz both ways (Fusion's default sends at 32 Hz): every packet wait and the
        /// clients' interpolation buffer are halved. The server's runtime configuration carries these rates to clients.
        /// </summary>
        public static TickRate.Selection DedicatedTickRate => new TickRate.Selection
        {
            Client = 64,
            ClientSendInterval = 1,
            ServerTickInterval = 1,
            ServerSendInterval = 1
        };
    }
}
