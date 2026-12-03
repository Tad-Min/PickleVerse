// Mục đích tệp: thành phần mạng trận đấu phát lại.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using PickleVerse.Replays;
using PickleVerse.Shop;
using UnityEngine;
namespace PickleVerse.Multiplayer
{
    public sealed partial class NetworkMatch
    {
        ReplayRecorder replay;
        /// <summary>Present the matching local actor effect when replaying a recorded game event.</summary>
        void ReplayEventEffect(string kind, string detail)
        {
            if (kind == "Miss" && !IsServer)
                NetworkPlayer.All.FirstOrDefault(p => p.Identity.ToString() == detail)?.Actor?.MissContact();
            replay?.Event(kind, detail);
        }
        /// <summary>Resolve the replay and initialize it when needed.</summary>
        void EnsureReplay()
        {
            if (!IsServer || replay || !Started || Finished || Roster == null)
                return;
#if !UNITY_SERVER
            if (!PickleVerse.Progression.ProgressionRuntime.Exists) return;
#endif
            var actors = NetworkPlayer.All.Where(p => p && p.IsSpawned && p.Actor).OrderBy(p => p.Identity.ToString()).ToArray();
            if (actors.Length != Roster.Count)
                return;
            replay = gameObject.AddComponent<ReplayRecorder>();
#if UNITY_SERVER
            string writer = DedicatedWorker.Instance.ReplayWriter;
            IReplayRepository storage = DedicatedWorker.Instance.Replays;
#else
            string writer = PickleVerse.Progression.ProgressionRuntime.Instance.Player.id;
            IReplayRepository storage = null;
#endif
            replay.Begin(new ReplayMetadata { playerId = writer, matchId = Roster.matchId, startedUtcTicks = StartedUtc, night = Roster.night },
                actors.Select(p => new ReplayActorSource { root = p.Actor.transform, paddle = p.Actor.paddle ? p.Actor.paddle.transform : null, id = p.Identity.ToString(), name = Roster.Find(p.Identity.ToString())?.name, team = p.Team, visualId = p.Female ? "Female" : "Male", paddleId = p.PaddleSkin.ToString() }).ToArray(),
                () => Body ? Body.transform.position : BallPosition,
                () => new ReplayFrame { scoreA = ScoreA, scoreB = ScoreB, gamesA = GamesA, gamesB = GamesB, status = Status.ToString() }, storage: storage, visualBall: Body ? Body.transform : null);
        }
    }
}
