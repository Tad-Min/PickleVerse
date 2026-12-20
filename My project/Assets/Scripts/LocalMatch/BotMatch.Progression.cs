// Mục đích tệp: thành phần bot trận đấu tiến trình.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PickleVerse.Progression;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    public sealed partial class BotMatch
    {
        StrokeProgressTracker progressStrokes = new StrokeProgressTracker();
        System.Random botAccuracyRandom = new System.Random(731);
        readonly BotContactChance rankedBotContact = new BotContactChance();
        MatchResult progressionResult;
        bool progressionCompleted;
        Task beginningProgression = Task.CompletedTask, savingProgression = Task.CompletedTask;
        string startRequestId, finishRequestId;
        MatchResult resultToSave;
        bool startingProgression;
        /// <summary>The server is still registering the match, so it cannot begin yet.</summary>
        public bool Starting => startingProgression;
        /// <summary>Why the server did not register the match; empty when it did.</summary>
        public string StartError { get; private set; } = "";
        CoachingSession coachingSession;
        int gameStartSide = -1;
        /// <summary>Check the bot missed contact condition for the actor.</summary>
        public bool BotMissedContact(MatchActor actor) => actor.playerId == 1 &&
            (progressionResult?.kind == MatchKind.RankedBot || botDifficulty == 3) && rankedBotContact.Missed(Rules.Stroke);
        /// <summary>Attempt to resolve the ranked bot contact and report whether it succeeds.</summary>
        bool TryRankedBotContact(MatchActor actor)
        {
            if (actor.playerId != 1 || (progressionResult?.kind != MatchKind.RankedBot && botDifficulty != 3))
                return true;
            bool hit = rankedBotContact.Resolve(botAccuracyRandom, botDifficulty == 3 && behaviorBot ? behaviorBot.Elo : progressionResult.opponentElo,
                Rules.Stroke, isServe: actor.Intent.kind == ShotKind.Serve);
            if (!hit)
            {
                actor.MissContact();
                replay?.Event("Miss", actor.playerId.ToString());
            }
            return hit;
        }
        /// <summary>Begin the progression match.</summary>
        void BeginProgressionMatch()
        {
            botAccuracyRandom = new System.Random(731);
            progressStrokes = new StrokeProgressTracker();
            gameStartSide = human.end;
            if (!Application.isPlaying)
                return;
            var runtime = ProgressionRuntime.Instance;
            var player = runtime.Player;
            progressionCompleted = false;
            bool ranked = RankedBotLaunch.Active;
            if (ranked && botDifficulty == 3)
                botDifficulty = 1;
            if (botDifficulty == 3 && !ranked)
            {
                behaviorBot = GetComponent<BhTreeBot>() ?? gameObject.AddComponent<BhTreeBot>();
                var tier = CoachingRuntime.Instance?.PracticeTier;
                int practiceElo = tier?.status == "ready" ? tier.tier == "beginner" ? 100 : tier.tier == "intermediate" ? 500 : 2000 : player.elo;
                behaviorBot.Initialize(this, practiceElo);
            }
            progressionResult = null;
            startRequestId = Guid.NewGuid().ToString("N");
            beginningProgression = StartProgressionAsync(ranked ? MatchKind.RankedBot : MatchKind.BotPractice);
            ProgressionRuntime.Quitting -= OnProgressionQuit;
            ProgressionRuntime.Quitting += OnProgressionQuit;
        }
        /// <summary>Start the progression.</summary>
        async Task StartProgressionAsync(MatchKind kind)
        {
            startingProgression = true;
            StartError = "";
            try
            {
                await savingProgression;
                var snapshot = await ProgressionRuntime.Instance.StartBotAsync(kind, startRequestId, botDifficulty);
                if (!this)
                    return;
                progressionResult = JsonConvert.DeserializeObject<MatchResult>(JsonConvert.SerializeObject(snapshot.player.pendingMatch));
                if (progressionResult == null)
                    throw new InvalidOperationException("Máy chủ chưa xác nhận mã trận.");
                resultToSave = null;
                finishRequestId = null;
                BeginReplay();
                coachingSession = CoachingRuntime.Instance.Begin(progressionResult.id, "match");
                ActorTelemetry.Bind(human, coachingSession);
            }
            catch (Exception error)
            {
                if (this)
                {
                    StartError = error.Message;
                    Message = "Chưa tạo được trận trực tuyến: " + error.Message + " • Bấm Thử lại.";
                }
                throw;
            }
            finally
            {
                if (this)
                    startingProgression = false;
            }
        }
        /// <summary>Capture the progression game.</summary>
        void CaptureProgressionGame()
        {
            if (progressionResult == null || progressionResult.scores.Count >= Rules.GameNumber)
                return;
            progressionResult.scores.Add(new GameScore(Rules.Points[0], Rules.Points[1], true, gameStartSide));
        }
        /// <summary>Complete the progression match.</summary>
        void CompleteProgressionMatch(bool forfeit)
        {
            if (progressionResult == null || progressionCompleted || !ProgressionRuntime.Exists)
                return;
            progressionCompleted = true;
            replay?.Event("MatchEnd", forfeit ? "Forfeit" : "Complete");
            replay?.Finish(!forfeit);
            CoachingRuntime.Instance?.Close(coachingSession, forfeit);
            progressionResult.outcome = forfeit ? MatchOutcome.Lost : Rules.Winner == 0 ? MatchOutcome.Won : MatchOutcome.Lost;
            progressionResult.localForfeit = forfeit;
            progressionResult.reason = forfeit ? "Chủ động rời hoặc chơi lại khi trận chưa kết thúc" : "";
            progressionResult.endedUtcTicks = DateTime.UtcNow.Ticks;
            progressionResult.gamesWon = Rules.Games[0];
            progressionResult.gamesLost = Rules.Games[1];
            progressionResult.validReturns = progressStrokes.Returns(0);
            progressionResult.validServes = progressStrokes.Serves(0);
            if (forfeit && !Rules.GameFinished)
                progressionResult.scores.Add(new GameScore(Rules.Points[0], Rules.Points[1], false, gameStartSide));
            resultToSave = JsonConvert.DeserializeObject<MatchResult>(JsonConvert.SerializeObject(progressionResult));
            finishRequestId = Guid.NewGuid().ToString("N");
            savingProgression = SaveProgressionAsync();
            RankedBotLaunch.Clear();
        }
        string pendingQuickTip;
        /// <summary>Show a pending quick coaching tip after the frame's normal match update.</summary>
        void LateUpdate()
        {
            UpdateMarker();
            if (string.IsNullOrEmpty(pendingQuickTip)) return;
            if (hud) hud.view.ShowTip(pendingQuickTip);
            pendingQuickTip = null;
        }
        public string CoachingMatchId => progressionResult?.id;
        /// <summary>Save the progression.</summary>
        async Task SaveProgressionAsync()
        {
            var payload = resultToSave;
            string request = finishRequestId;
            if (payload == null)
                return;
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    await ProgressionRuntime.Instance.FinishBotAsync(payload, request);
                    // The API accepts match telemetry only after it has saved the result, so the
                    // coaching upload starts now instead of waiting for the periodic retry.
                    CoachingRuntime.Instance?.UploadSoon();
                    return;
                }
                catch (Exception error)
                {
                    if (this)
                        Message = "Chưa lưu được kết quả trực tuyến: " + error.Message + " • Chơi lại hoặc Thoát sẽ thử gửi lại.";
                    if (attempt >= 2)
                        throw;
                    await Task.Delay(1000 * (attempt + 1));
                }
            }
        }
        /// <summary>Flush the progression.</summary>
        async Task FlushProgressionAsync()
        {
            try
            {
                await beginningProgression;
            }
            catch { }
            if (resultToSave != null && (savingProgression.IsFaulted || savingProgression.IsCanceled))
                savingProgression = SaveProgressionAsync();
            await savingProgression;
        }
        /// <summary>Handle the progression quit callback for bot match.</summary>
        void OnProgressionQuit()
        {
            CompleteProgressionMatch(true);
        }
        /// <summary>Finalize local match progression when the component is destroyed.</summary>
        void OnDestroy()
        {
            ProgressionRuntime.Quitting -= OnProgressionQuit;
            if (Application.isPlaying)
                CompleteProgressionMatch(true);
        }
    }
}
