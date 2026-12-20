// Mục đích tệp: hiển thị kết quả trận trực tuyến và điều hướng sau khi trận kết thúc.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Giao diện dựng sẵn trong Prefabs/UI/Match Summary.prefab.
using System.Collections;
using System.Linq;
using PickleVerse.LocalMatch;
using PickleVerse.Progression;
using PickleVerse.Replays;
using PickleVerse.Settings;
using PickleVerse.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// The summary reads the saved, idempotently applied result, including the actual Elo floor. It lies over the
    /// celebration of the player's own side, which keeps moving behind it.
    /// </summary>
    public sealed class MultiplayerResultScreen : MonoBehaviour
    {
        const float BarDelay = .5f, BarTime = .9f;
        UiParts panel;
        /// <summary>The named pieces of the summary.</summary>
        public UiParts Panel => panel ? panel : panel = transform.Find("Panel").GetComponent<UiParts>();
        public bool IsVisible => Panel.gameObject.activeSelf;
        public string RenderedMatchId { get; private set; }
        public string EloText => Panel.Label("Delta").text;
        internal string MatchId { get; private set; }
        MultiplayerApp app;
        MultiplayerCourtUI court;
        EventSystem focusedEventSystem;
        MatchResult shown;
        bool connectionClosed, failed;
        float presentedAt, rankTarget, xpTarget;
        long coinsBefore, xpBefore;
        string partner = "";

        internal static MultiplayerResultScreen Create(MultiplayerApp app, string matchId, MultiplayerCourtUI court)
        {
            // The app survives the court scene that Fusion unloads on shutdown.
            var screen = Instantiate(ScreenUiTheme.Current.matchSummary, app.transform).GetComponent<MultiplayerResultScreen>();
            screen.name = "Online Match Results";
            screen.app = app;
            screen.court = court;
            screen.MatchId = matchId;
            // The stored result lists the opponents only, so the partner's name comes from the roster of this match.
            var own = app.Roster?.matchId == matchId ? app.Roster.Find(app.PlayerId) : null;
            if (own != null)
                screen.partner = app.Roster.members.FirstOrDefault(m => m.team == own.team && m.id != own.id)?.name ?? "";
            if (ProgressionRuntime.Exists)
            {
                var player = ProgressionRuntime.Instance.Player;
                screen.coinsBefore = player.coins;
                screen.xpBefore = player.totalXp;
            }
            if (court)
                court.resultScreen = screen;
            screen.Panel.Click("Room", () => _ = app.ExecuteAsync(() => app.ReturnToRoomAsync("Trận đã kết thúc.")));
            screen.Panel.Click("Home", () => _ = app.ExecuteAsync(app.ReturnFromResultToMenuAsync));
            screen.Panel.Click("Watch", screen.Watch);
            foreach (var button in screen.Panel.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(screen, button);
            return screen;
        }

        public void Open()
        {
            if (IsVisible)
                return;
            if (court)
            {
                court.ClearTouch();
                court.CloseHelp();
            }
            bool celebrating = court && court.cinematic && court.cinematic.HasOutcome;
            if (celebrating)
                court.cinematic.StandBehindSummary();
            Panel.Show("Backdrop", !celebrating);
            if (RenderedMatchId == null)
                ShowPending();
            Panel.gameObject.SetActive(true);
            Update();
        }
        internal void MarkDisconnected() => connectionClosed = true;
        internal void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        void Update()
        {
            if (!IsVisible)
                return;
            var events = MatchPresentationUi.EnsureEventSystem(transform);
            bool free = app && !app.Busy && (connectionClosed || RenderedMatchId != null);
            Panel.Press("Room").interactable = Panel.Press("Home").interactable = free;
            if (events != focusedEventSystem)
            {
                focusedEventSystem = events;
                focusedEventSystem.SetSelectedGameObject(Panel.Press("Room").gameObject);
            }
            if (ProgressionRuntime.Exists && RenderedMatchId != MatchId)
            {
                var player = ProgressionRuntime.Instance.Player;
                var result = player.history.Find(r => r.id == MatchId);
                if (result != null)
                    Present(player, result);
            }
            if (RenderedMatchId == null)
            {
                if (!failed)
                    Panel.Find("Pending Ball").localScale = Vector3.one * (1 + .12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.2f)));
                return;
            }
            Panel.Press("Watch").interactable = free && ReplayReady;
            float t = Mathf.Clamp01((Time.unscaledTime - presentedAt - BarDelay) / BarTime), eased = 1 - Mathf.Pow(1 - t, 3);
            Panel.Fill("Rank Bar", rankTarget * eased);
            Panel.Fill("Xp Bar", xpTarget * eased);
        }

        /// <summary>Waiting for the server to confirm the stored result.</summary>
        void ShowPending()
        {
            Panel.Show("Result", false);
            Panel.Show("Pending", true);
            Panel.Text("Pending Title", "ĐANG LƯU KẾT QUẢ");
            Panel.Text("Pending Note", "Máy chủ đang lưu kết quả, Elo và phần thưởng.");
        }
        internal void ShowSyncFailure()
        {
            if (RenderedMatchId != null)
                return;
            failed = true;
            Panel.Text("Pending Title", "CHƯA TẢI ĐƯỢC KẾT QUẢ");
            Panel.Text("Pending Note", "Bạn xem lại được kết quả trong Lịch sử đấu sau khi đồng bộ.");
        }

        public void Present(PlayerProfile player, MatchResult result)
        {
            shown = result;
            bool won = result.outcome == MatchOutcome.Won;
            string rival = result.opponents.Count > 0 ? string.Join(", ", result.opponents.Select(p => p.name)) : "Đối thủ";
            Panel.Show("Banner Win", won);
            Panel.Show("Banner Lose", !won);
            Panel.Text("Banner Title", MatchSummaryFormat.Title(result), won ? ScreenUiTheme.Ink : ScreenUiTheme.Text);

            Panel.Text("Kind", result.KindLabel.Replace(" · ", " "));
            long ticks = result.endedUtcTicks - result.startedUtcTicks;
            Panel.Text("Minutes", result.startedUtcTicks > 0 && ticks > 0 ? Mathf.Max(1, Mathf.RoundToInt((float)System.TimeSpan.FromTicks(ticks).TotalMinutes)) + " phút" : "");
            Panel.Text("Own Games", result.gamesWon.ToString(), won ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
            Panel.Text("Rival Games", result.gamesLost.ToString(), won ? ScreenUiTheme.Faded : ScreenUiTheme.Ink);
            ScreenUiTheme.Avatar(Panel.Find("Own Avatar"), player.playerName, true);
            ScreenUiTheme.Avatar(Panel.Find("Rival Avatar"), rival);
            WriteNames("Own Name", partner.Length > 0 ? player.playerName + "\n" + partner : player.playerName);
            WriteNames("Rival Name", rival.Replace(", ", "\n"));
            var games = result.scores.Where(g => g != null).ToArray();
            for (int i = 0; i < 3; i++)
            {
                bool played = i < games.Length, ahead = played && games[i].own > games[i].opponent;
                Panel.Text("Own Game " + (i + 1), played ? games[i].own.ToString() : "", ahead ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
                Panel.Text("Rival Game " + (i + 1), played ? games[i].opponent.ToString() : "", ahead ? ScreenUiTheme.Faded : ScreenUiTheme.Ink);
            }
            Panel.Text("Points", result.points.ToString());
            Panel.Text("Serves", result.validServes.ToString());
            Panel.Text("Returns", result.validReturns.ToString());
            Panel.Text("Context", MatchSummaryFormat.Context(result));

            Panel.Text("Delta", result.Ranked ? MatchSummaryFormat.Signed(result.eloDelta) : "0",
                !result.Ranked || result.eloDelta == 0 ? ScreenUiTheme.Muted : result.eloDelta > 0 ? ScreenUiTheme.Gold : ScreenUiTheme.SoftCoral);
            Panel.Text("Elo Line", MatchSummaryFormat.EloLine(result, player.elo));
            string rank = EloPolicy.Rank(player.elo);
            var colour = ScreenUiTheme.RankColor(rank);
            Panel.Picture("Rank Ball").color = colour;
            Panel.Text("Rank", rank, colour);
            var next = MatchSummaryFormat.NextRankElo(player.elo);
            Panel.Text("Rank Note", next.HasValue ? $"Còn {next.Value - player.elo:N0} Elo lên {EloPolicy.Rank(next.Value)}" : "Hạng cao nhất");
            int shift = MatchSummaryFormat.RankShift(result);
            Panel.Show("Shift Tape", shift != 0);
            Panel.Text("Shift", shift > 0 ? "THĂNG HẠNG" : "XUỐNG HẠNG");
            rankTarget = MatchSummaryFormat.RankProgress(player.elo);

            Panel.Text("Level", "Cấp " + player.level);
            Panel.Text("Xp", $"{player.levelXp:N0} / {player.NextLevelXp:N0} XP");
            xpTarget = MatchSummaryFormat.Ratio(player.levelXp, player.NextLevelXp);
            // What the account gained between the last rally and the saved result.
            long coins = player.coins - coinsBefore, xp = player.totalXp - xpBefore;
            Panel.Show("Rewards", coins > 0 || xp > 0);
            Panel.Text("Tokens", "+" + coins.ToString("N0"));
            Panel.Text("Gained Xp", $"+{xp:N0} XP");

            RenderedMatchId = result.id;
            presentedAt = Time.unscaledTime;
            Panel.Show("Pending", false);
            Panel.Show("Result", true);
            CoachingSessionView.Bind(Panel.Press("Coach"), result.id, "match", () => MultiplayerApp.Instance.ReturnToModeSelectionAsync());
        }

        /// <summary>A pair is written on two lines in the middle of the row.</summary>
        void WriteNames(string piece, string names)
        {
            Panel.Text(piece, names);
            Panel.Label(piece).verticalAlignment = names.Contains("\n") ? TMPro.VerticalAlignmentOptions.Geometry : TMPro.VerticalAlignmentOptions.Capline;
        }
        bool ReplayReady
        {
            get
            {
                if (shown == null || !(ReplayStorage.Repository is OnlineReplayRepository replays))
                    return false;
                try { return replays.FinalizedAvailability(shown.playerId, shown.id) == true || replays.Read(shown.playerId, shown.id)?.complete == true; }
                catch (System.Exception) { return false; }
            }
        }
        /// <summary>Leave the finished match, then open its recording from the lobby.</summary>
        void Watch()
        {
            var result = shown;
            var runner = app;
            _ = app.ExecuteAsync(async () =>
            {
                await runner.ReturnFromResultToMenuAsync();
                runner.StartCoroutine(OpenReplay(result));
            });
        }
        static IEnumerator OpenReplay(MatchResult result)
        {
            while (SceneManager.GetActiveScene().name != "Menu" || SceneLoading.IsBlocking || LobbyNavigation.IsBusy)
                yield return null;
            ReplayLaunch.Select(result.playerId, result.id, LobbyNavigation.ReturnToLobby);
            LobbyNavigation.OpenReplay();
        }
    }
}
