// Mục đích tệp: thành phần Photon Callbacks.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public sealed class PhotonCallbacks : MonoBehaviour, INetworkRunnerCallbacks
    {
        public Action<NetworkRunner, PlayerRef> Joined, Left;
        public Action<NetworkRunner> SceneStarted, SceneDone;
        public Action<NetworkRunner, ShutdownReason> Stopped;
        [NonSerialized]
        public List<SessionInfo> Sessions = new List<SessionInfo>();
        public bool HasSessionList;
        public Action<PlayerRef, byte[]> Reliable;
        public Action<NetworkRunner, NetworkInput> Input;
        public Func<byte[], bool> Admission;
        /// <summary>Handle the player joined callback for Photon callbacks.</summary>
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) => Joined?.Invoke(runner, player);
        /// <summary>Handle the player left callback for Photon callbacks.</summary>
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) => Left?.Invoke(runner, player);
        /// <summary>Handle the shutdown callback for Photon callbacks.</summary>
        public void OnShutdown(NetworkRunner runner, ShutdownReason reason) => Stopped?.Invoke(runner, reason);
        /// <summary>Handle the scene load start callback for Photon callbacks.</summary>
        public void OnSceneLoadStart(NetworkRunner runner) => SceneStarted?.Invoke(runner);
        /// <summary>Handle the scene load done callback for Photon callbacks.</summary>
        public void OnSceneLoadDone(NetworkRunner runner) => SceneDone?.Invoke(runner);
        /// <summary>Handle the session list updated callback and update the sessions.</summary>
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessions)
        {
            Sessions = sessions;
            HasSessionList = true;
        }
        /// <summary>Provide the on object exit aoi hook without additional work in this Photon callbacks.</summary>
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        /// <summary>Provide the on object enter aoi hook without additional work in this Photon callbacks.</summary>
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        /// <summary>Handle the input callback for Photon callbacks.</summary>
        public void OnInput(NetworkRunner runner, NetworkInput input) => Input?.Invoke(runner, input);
        /// <summary>Provide the on input missing hook without additional work in this Photon callbacks.</summary>
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        /// <summary>Provide the on connected to server hook without additional work in this Photon callbacks.</summary>
        public void OnConnectedToServer(NetworkRunner runner) { }
        /// <summary>Provide the on disconnected from server hook without additional work in this Photon callbacks.</summary>
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        /// <summary>Handle the connect request callback for Photon callbacks.</summary>
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        { if (Admission == null || Admission(token)) request.Accept(); else request.Refuse(); }
        /// <summary>Provide the on connect failed hook without additional work in this Photon callbacks.</summary>
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        /// <summary>Provide the on user simulation message hook without additional work in this Photon callbacks.</summary>
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        /// <summary>Handle the reliable data received callback for Photon callbacks.</summary>
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            if (data.Length <= 16384)
                Reliable?.Invoke(player, data.ToArray());
        }
        /// <summary>Provide the on reliable data progress hook without additional work in this Photon callbacks.</summary>
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        /// <summary>Provide the on custom authentication response hook without additional work in this Photon callbacks.</summary>
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        /// <summary>Provide the on host migration hook without additional work in this Photon callbacks.</summary>
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken token) { }
    }
}
