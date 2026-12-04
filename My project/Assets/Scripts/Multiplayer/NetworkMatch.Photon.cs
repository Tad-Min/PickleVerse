// Mục đích tệp: thành phần mạng trận đấu Photon.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using Fusion;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PickleVerse.Multiplayer
{
    public sealed partial class NetworkMatch
    {
        readonly MatchResultTransfer resultTransfer = new MatchResultTransfer();
        string resultTransferId;
        readonly HashSet<ulong> resultAcknowledgements = new HashSet<ulong>();
        public bool ResultsDelivered => !string.IsNullOrEmpty(ProgressionResults) && MultiplayerApp.Instance.ClientIdentities.Keys.All(resultAcknowledgements.Contains);
        /// <summary>React to synchronized start and finish flags during Fusion rendering.</summary>
        public override void Render()
        {
            if (renderedStarted != Started)
            {
                renderedStarted = Started;
                StartChanged(!Started, Started);
            }
            if (renderedFinished != Finished)
            {
                renderedFinished = Finished;
                ResultChanged(!Finished, Finished);
            }
        }
        /// <summary>Send the kind.</summary>
        void Send(string kind) => PhotonSession.Find(Runner).Send(Object.StateAuthority, Object, kind, new object[0]);
        /// <summary>Broadcast the kind.</summary>
        void Broadcast(string kind, params object[] values)
        {
            foreach (var peer in Runner.ActivePlayers)
                PhotonSession.Find(Runner).Send(peer, Object, kind, values);
        }
        /// <summary>Handle the court ready RPC on the receiving peer.</summary>
        void CourtReadyRpc() => Send("court-ready");
        /// <summary>Handle the court revealed RPC on the receiving peer.</summary>
        void CourtRevealedRpc() => Send("court-revealed");
        /// <summary>Send the progression results to peers.</summary>
        void SendProgressionResultsToPeers()
        {
            foreach (var peer in Runner.ActivePlayers)
                if (peer != Runner.LocalPlayer) SendProgressionResults(peer);
        }
        /// <summary>Send the progression results.</summary>
        void SendProgressionResults(PlayerRef destination)
        {
            if (string.IsNullOrEmpty(ProgressionResults)) return;
            string[] parts = MatchResultTransfer.Encode(ProgressionResults);
            string id = resultTransferId ?? (resultTransferId = Guid.NewGuid().ToString("N"));
            for (int i = 0; i < parts.Length; i++)
                PhotonSession.Find(Runner).Send(destination, Object, "result-part", new object[] { id, i, parts.Length, parts[i] });
        }
        /// <summary>Handle the leave RPC on the receiving peer.</summary>
        void LeaveRpc() => Send("leave");
        /// <summary>Handle the match sound RPC on the receiving peer.</summary>
        void MatchSoundRpc(int sound) => Broadcast("sound", sound);
        /// <summary>Handle the announcement RPC on the receiving peer.</summary>
        void AnnouncementRpc(string title, string detail, int tone, float duration) => Broadcast("announce", title, detail, tone, duration);
        /// <summary>Handle the replay event RPC on the receiving peer.</summary>
        void ReplayEventRpc(string kind, string detail) => Broadcast("replay-event", kind, detail);
        /// <summary>Handle the audience RPC on the receiving peer.</summary>
        void AudienceRpc(int winner, bool point, bool finished) => Broadcast("audience", winner, point, finished);
        /// <summary>Receive the Photon message.</summary>
        public void ReceivePhotonMessage(PlayerRef source, string kind, string payload)
        {
            var a = JArray.Parse(payload);
            if (HasStateAuthority && kind == "result-ack" && a.Count == 1 && a[0].Value<string>() == resultTransferId && MultiplayerApp.Instance.ClientIdentities.ContainsKey((ulong)source.RawEncoded))
            { resultAcknowledgements.Add((ulong)source.RawEncoded); return; }
            if (HasStateAuthority && MultiplayerApp.Instance.ClientIdentities.ContainsKey((ulong)source.RawEncoded) && a.Count == 0)
            {
                if (kind == "court-ready")
                    CourtReadyFrom(source);
                else if (kind == "court-revealed")
                    CourtRevealedFrom(source);
                else if (kind == "leave")
                    LeaveFrom(source);
                else if (kind == "request-results")
                    SendProgressionResults(source);
                else
                    SurrenderFrom(source, kind);
            }
            if (source != Object.StateAuthority)
                return;
            if (kind == "result-part" && a.Count == 4)
            {
                if (resultTransfer.Add(a[0].Value<string>(), a[1].Value<int>(), a[2].Value<int>(), a[3].Value<string>(), out var result))
                {
                    if (result != ProgressionResults)
                    {
                        ProgressionResults = result;
                        resultTransferId = a[0].Value<string>();
                        ResultsAvailable(null, result);
                    }
                    PhotonSession.Find(Runner).Send(Object.StateAuthority, Object, "result-ack", new object[] { a[0].Value<string>() });
                }
            }
            else if (kind == SurrenderOpened || kind == SurrenderClosed)
                ReceiveSurrender(kind, a);
            else if (kind == "sound" && a.Count == 1)
                SoundEffect(a[0].Value<int>());
            else if (kind == "announce" && a.Count == 4)
                AnnouncementEffect(a[0].Value<string>(), a[1].Value<string>(), a[2].Value<int>(), a[3].Value<float>());
            else if (kind == "replay-event" && a.Count == 2)
                ReplayEventEffect(a[0].Value<string>(), a[1].Value<string>());
            else if (kind == "audience" && a.Count == 3)
                PickleVerse.LocalMatch.StadiumAudience.Rally(gameObject.scene, a[0].Value<int>(), a[1].Value<bool>(), a[2].Value<bool>());
            else if (kind == "coaching-shot" && a.Count == 1)
                ReceiveCoachingShot(a[0].Value<string>());
            else if (kind == "coaching-checkpoint" && a.Count == 1)
                ReceiveCoachingCheckpoint(a[0].Value<bool>());
        }
    }
}
