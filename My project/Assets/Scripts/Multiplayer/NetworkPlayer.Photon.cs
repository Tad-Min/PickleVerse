// Mục đích tệp: thành phần mạng người chơi Photon.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    public sealed partial class NetworkPlayer
    {
        /// <summary>Send the kind.</summary>
        void Send(string kind, params object[] values) => PhotonSession.Find(Runner).Send(Object.StateAuthority, Object, kind, values);
        /// <summary>Broadcast the kind.</summary>
        void Broadcast(string kind, params object[] values)
        {
            foreach (var peer in Runner.ActivePlayers)
                PhotonSession.Find(Runner).Send(peer, Object, kind, values);
        }
        /// <summary>Create the vector3 for network player.</summary>
        static Vector3 V(JArray a, int i) => new Vector3(a[i].Value<float>(), a[i + 1].Value<float>(), a[i + 2].Value<float>());
        /// <summary>Receive the Photon message.</summary>
        public void ReceivePhotonMessage(PlayerRef source, string kind, string payload)
        {
            var a = JArray.Parse(payload);
            if (HasStateAuthority && source == ControllerPeer)
            {
                if (kind == "shot" && a.Count == 8)
                    ShotFrom(a[0].Value<int>(), a[1].Value<bool>(), a[2].Value<bool>(), new Vector2(a[3].Value<float>(), a[4].Value<float>()), a[5].Value<bool>(), a[6].Value<string>(), a[7].Value<int>());
                // A mouse shot adds the button, charge, overhold and target x and z to the eight values of a key shot.
                else if (kind == "shot" && a.Count == 13)
                    AimedShotFrom(a[0].Value<int>(), a[1].Value<bool>(), new Vector2(a[3].Value<float>(), a[4].Value<float>()), a[5].Value<bool>(), a[6].Value<string>(), a[7].Value<int>(),
                        a[8].Value<int>(), a[9].Value<float>(), a[10].Value<float>(), new Vector2(a[11].Value<float>(), a[12].Value<float>()));
            }
            if (HasStateAuthority || source != Object.StateAuthority)
                return;
            if (kind == "teleport" && a.Count == 5)
                TeleportEffect(V(a, 0), a[3].Value<uint>(), a[4].Value<int>());
            else if (kind == "swing" && a.Count == 10)
                ScheduleSwing(a[0].Value<int>(), a[1].Value<bool>(), a[2].Value<bool>(), V(a, 3), a[6].Value<float>(), a[7].Value<double>(), a[8].Value<string>(), a[9].Value<int>());
            else if (kind == "contact" && a.Count == 12)
                ScheduleContact(a[0].Value<bool>(), V(a, 1), a[4].Value<bool>(), V(a, 5), a[8].Value<double>(), a[9].Value<byte>(), a[10].Value<string>(), a[11].Value<int>());
            else if (kind == "shot-rejected" && a.Count == 2 && a[1].Value<int>() == Frame.motionEpoch && predictedShots.RejectCurrent(a[0].Value<string>()))
            {
                // A rejected prediction is a whiff: close contact but finish recovery.
                // Server latency must not let another press restart the current strike.
                if (Actor.Swinging) Actor.MissContact();
            }
            else if (kind == "split" && a.Count == 0)
                poseEvents.Enqueue((double.NegativeInfinity, _ => Actor.SplitStep()));
            else if (kind == "react" && a.Count == 2)
            {
                bool won = a[0].Value<bool>(), matchOver = a[1].Value<bool>();
                poseEvents.Enqueue((double.NegativeInfinity, _ => Actor.Reaction(won, matchOver)));
            }
        }
        /// <summary>Handle the shot server RPC on the receiving peer.</summary>
        void ShotServerRpc(int kind, bool attack, bool cross, Vector2 axes, bool run, string requestId, int epoch) => Send("shot", kind, attack, cross, axes.x, axes.y, run, requestId, epoch);
        /// <summary>Handle the reject shot client RPC on the receiving peer.</summary>
        void RejectShotClientRpc(string requestId, int epoch) => PhotonSession.Find(Runner).Send(ControllerPeer, Object, "shot-rejected", new object[] { requestId, epoch });
        /// <summary>Handle the teleport client RPC on the receiving peer.</summary>
        void TeleportClientRpc(Vector3 p, uint sequence, int end) => Broadcast("teleport", p.x, p.y, p.z, sequence, end);
        /// <summary>Handle the swing client RPC on the receiving peer.</summary>
        void SwingClientRpc(int kind, bool attack, bool cross, Vector3 p, float delay, double time, string requestId, int epoch) => Broadcast("swing", kind, attack, cross, p.x, p.y, p.z, delay, time, requestId, epoch);
        /// <summary>Handle the contact client RPC on the receiving peer.</summary>
        void ContactClientRpc(bool volley, Vector3 p, bool successful, Vector3 velocity, double time, byte grade, string requestId, int epoch) => Broadcast("contact", volley, p.x, p.y, p.z, successful, velocity.x, velocity.y, velocity.z, time, grade, requestId, epoch);
        /// <summary>Handle the split-step client RPC on the receiving peer.</summary>
        void SplitStepClientRpc() => Broadcast("split");
        /// <summary>Handle the react client RPC on the receiving peer.</summary>
        void ReactClientRpc(bool won, bool over) => Broadcast("react", won, over);
    }
}
