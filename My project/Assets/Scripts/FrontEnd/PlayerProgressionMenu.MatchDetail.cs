// Mục đích tệp: thành phần người chơi tiến trình menu trận đấu chi tiết.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using PickleVerse.Progression;
using PickleVerse.Services;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    public sealed partial class PlayerProgressionMenu
    {
        [Serializable] sealed class DetailData
        {
            public int teamAWins, teamBWins, mode;
            public int? eloDelta;
            public string kind, reason;
            public DateTime endedAt;
            public GameData[] games;
            public PlayerData[] players;
        }
        [Serializable] sealed class GameData
        {
            public int gameNumber, teamAScore, teamBScore;
            public int? teamAStartSide;
            public bool completed;
        }
        [Serializable] sealed class PlayerData
        {
            public Guid playerId;
            public string name, analysisState;
            public int team;
            public bool canReport;
            public GameTechniqueMetrics[] games;
        }

        UiParts detail;
        UiRows gameRows, statsHeadings, statsPlayers, statsShots, detailMessages;
        MatchResult detailMatch;
        DetailData detailData;
        bool showStatistics;
        int detailRequest;
        bool DetailOpen => detail && detail.gameObject.activeSelf;

        /// <summary>Connect the match detail sheet that lies over the history page.</summary>
        void BindMatchDetail()
        {
            detail = panel.Part("Match Detail");
            gameRows = new UiRows(detail.Part("Game Row"));
            statsHeadings = new UiRows(detail.Part("Stats Game"));
            statsPlayers = new UiRows(detail.Part("Stats Player"));
            statsShots = new UiRows(detail.Part("Stats Shot"));
            detailMessages = new UiRows(detail.Part("Detail Message"));
            detail.Click("Back", BackToHistory);
            detail.Click("Detail Close", Close);
            detail.Click("Refresh", LoadMatchDetail);
            detail.Click("Score Tab", () => SelectMatchDetail(false));
            detail.Click("Stats Tab", () => SelectMatchDetail(true));
        }

        /// <summary>Open the match detail.</summary>
        void OpenMatchDetail(MatchResult result)
        {
            detailMatch = result;
            detailData = null;
            showStatistics = false;
            detail.gameObject.SetActive(true);
            historyReplayRows.RemoveAll(row => row.Note);
            BindHistoryReplay(result, detail.Press("Replay"), detail.Press("Replay").transform.Find("Label").GetComponent<TMP_Text>(), detail.Label("Replay Note"));
            // The history list already knows the score, so the sheet never opens empty.
            WriteDetailHeader(LocalDetail(result));
            LoadMatchDetail();
        }
        void HideMatchDetail()
        {
            detailRequest++;
            if (!detail)
                return;
            historyReplayRows.RemoveAll(row => row.Note);
            detail.gameObject.SetActive(false);
        }
        /// <summary>Process back to history and update object visibility.</summary>
        void BackToHistory() => HideMatchDetail();

        /// <summary>Load the match detail.</summary>
        async void LoadMatchDetail()
        {
            if (detailMatch == null) return;
            int request = ++detailRequest;
            var account = AccountRuntime.Ensure().Account;
            int session = account.SessionVersion;
            bool Current() => this && DetailOpen && session == account.SessionVersion && request == detailRequest;
            DetailMessage("Đang tải chi tiết trận…");
            try
            {
                if (!account.IsSignedIn)
                {
                    detailData = LocalDetail(detailMatch);
                    RenderMatchDetail();
                    return;
                }
                var result = await account.SendAuthorizedAsync<DetailData>("GET", $"api/Matches/{detailMatch.id}");
                if (!Current()) return;
                detailData = result;
                RenderMatchDetail();
            }
            catch (Exception error)
            {
                if (Current())
                    DetailMessage(error.Message);
            }
        }

        /// <summary>Create the detail data for player progression menu.</summary>
        DetailData LocalDetail(MatchResult result) => new DetailData
        {
            teamAWins = result.gamesWon, teamBWins = result.gamesLost, kind = result.kind.ToString(), mode = 1,
            eloDelta = result.Ranked ? result.eloDelta : (int?)null,
            endedAt = new DateTime(result.endedUtcTicks, DateTimeKind.Utc), reason = result.reason,
            games = result.scores.Select((score, index) => new GameData
            {
                gameNumber = index + 1, teamAScore = score.own, teamBScore = score.opponent,
                completed = score.completed, teamAStartSide = score.teamAStartSide
            }).ToArray(),
            players = new[] { new PlayerData { name = ProgressionRuntime.Instance.Player.playerName, team = 0 } }
                .Concat(result.opponents.Select(player => new PlayerData { name = player.name, team = 1 })).ToArray()
        };

        /// <summary>Select the match detail.</summary>
        void SelectMatchDetail(bool statistics)
        {
            showStatistics = statistics;
            if (detailData != null) RenderMatchDetail();
        }
        void ClearDetailRows()
        {
            gameRows.Clear();
            statsHeadings.Clear();
            statsPlayers.Clear();
            statsShots.Clear();
            detailMessages.Clear();
        }
        /// <summary>Show one line in place of the games.</summary>
        void DetailMessage(string message)
        {
            ClearDetailRows();
            detailMessages.Add().Text("Message", message);
        }

        /// <summary>Team of the signed-in player; their side is always drawn on the left.</summary>
        static int OwnTeam(PlayerData[] players)
        {
            var id = AccountRuntime.Instance ? AccountRuntime.Instance.Account.Profile?.UserId : null;
            return id.HasValue && players.FirstOrDefault(player => player.playerId == id.Value) is PlayerData me ? me.team : 0;
        }
        static bool IsMe(PlayerData player) => AccountRuntime.Instance && AccountRuntime.Instance.Account.Profile?.UserId == player.playerId;
        void WriteDetailHeader(DetailData data)
        {
            int own = OwnTeam(data.players);
            detail.Text("Kind", detailMatch.kind == MatchKind.Custom ? $"{detailMatch.KindLabel} {data.mode}v{data.mode}" : detailMatch.KindLabel.Replace(" · ", " "));
            detail.Text("When", data.endedAt.ToUniversalTime().AddHours(7).ToString("dd/MM/yyyy  HH:mm:ss"));
            detail.Text("Own Series", (own == 0 ? data.teamAWins : data.teamBWins).ToString());
            detail.Text("Other Series", (own == 0 ? data.teamBWins : data.teamAWins).ToString());
            detail.Show("Elo Tape", data.eloDelta.HasValue);
            detail.Text("Elo", $"{data.eloDelta ?? 0:+0;-0;0} Elo");
            detail.Text("Reason", data.reason ?? "");
            WriteTeam("Own", data.players.Where(player => player.team == own).ToArray(), own == 0 ? "Đội A (bạn)" : "Đội B (bạn)");
            WriteTeam("Other", data.players.Where(player => player.team != own).ToArray(), own == 0 ? "Đội B" : "Đội A");
        }
        void WriteTeam(string side, PlayerData[] players, string team)
        {
            bool solo = players.Length < 2;
            detail.Show(side + " Solo", solo);
            detail.Show(side + " Duo", !solo);
            var card = detail.Part(side + (solo ? " Solo" : " Duo"));
            card.Text("Team", team);
            for (int i = 0; i < (solo ? 1 : 2); i++)
            {
                string slot = solo ? "" : " " + (i + 1);
                var player = i < players.Length ? players[i] : null;
                card.Text("Name" + slot, player?.name ?? "");
                ScreenUiTheme.Avatar(card.Find("Avatar" + slot), player?.name, player != null && IsMe(player));
                card.Show("Report" + slot, player?.canReport == true);
#if !UNITY_SERVER
                if (player?.canReport == true)
                    card.Click("Report" + slot, () => ModerationOverlay.ShowReport(detailMatch.id, player.playerId));
#endif
            }
        }
        /// <summary>Render the match detail.</summary>
        void RenderMatchDetail()
        {
            ClearDetailRows();
            ScreenUiTheme.Selection(detail.Press("Score Tab"), !showStatistics);
            ScreenUiTheme.Selection(detail.Press("Stats Tab"), showStatistics);
            WriteDetailHeader(detailData);
            if (detailData.games.Length == 0)
                detailMessages.Add().Text("Message", "Trận này chưa ghi tỷ số từng ván.");
            foreach (var game in detailData.games)
                if (showStatistics) RenderGameTags(game, detailData.players);
                else RenderGameScore(game, detailData.players);
            detail.Get<ScrollRect>("Detail List").verticalNormalizedPosition = 1;
        }
        /// <summary>Render the game score.</summary>
        void RenderGameScore(GameData game, PlayerData[] players)
        {
            int own = OwnTeam(players), mine = own == 0 ? game.teamAScore : game.teamBScore, theirs = own == 0 ? game.teamBScore : game.teamAScore;
            var row = gameRows.Add("Game" + game.gameNumber);
            row.Text("Game", "Ván " + game.gameNumber);
            // Team A starts on the left when its side is -1.
            row.Text("Side", !game.completed ? "Chưa hoàn tất" : !game.teamAStartSide.HasValue ? "Chưa ghi phía sân"
                : (game.teamAStartSide == 1) == (own == 0) ? "Bắt đầu bên phải" : "Bắt đầu bên trái");
            row.Text("Own Points", mine.ToString(), mine >= theirs ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
            row.Text("Other Points", theirs.ToString(), theirs >= mine ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
            float full = Mathf.Max(11, mine, theirs);
            row.Fill("Own Bar", mine / full);
            row.Fill("Other Bar", theirs / full);
            row.Picture("Own Bar").color = mine > theirs ? ScreenUiTheme.Gold : ScreenUiTheme.Text;
            row.Picture("Other Bar").color = theirs > mine ? ScreenUiTheme.Coral : ScreenUiTheme.Text;
            row.Text("Winner", !game.completed || mine == theirs ? "" : mine > theirs ? "Bạn thắng" : "Đối thủ thắng", mine > theirs ? ScreenUiTheme.Gold : ScreenUiTheme.Muted);
        }
        static readonly Color Good = new Color32(28, 120, 80, 255), Bad = new Color32(208, 64, 42, 255);
        /// <summary>
        /// The coach's figures for one game: a row per player with four flip cards (shots, clean shots, clean share, errors),
        /// then a row per kind of shot with a bar, gold for clean shots and coral for errors, and the ways it went wrong.
        /// The signed-in player comes first, then their teammate, then the other side.
        /// </summary>
        void RenderGameTags(GameData game, PlayerData[] players)
        {
            int own = OwnTeam(players), mine = own == 0 ? game.teamAScore : game.teamBScore, theirs = own == 0 ? game.teamBScore : game.teamAScore;
            statsHeadings.Add("GameTags" + game.gameNumber).Text("Game", $"Ván {game.gameNumber}   ·   {mine} : {theirs}");
            foreach (var player in players.OrderBy(p => IsMe(p) ? 0 : p.team == own ? 1 : 2))
            {
                var figures = MatchStatistics.Summarize(player.games?.FirstOrDefault(entry => entry.gameNumber == game.gameNumber)?.metrics);
                var row = statsPlayers.Add("PlayerStats");
                row.Text("Player", player.name ?? "");
                row.Text("Role", IsMe(player) ? "Bạn" : player.team == own ? "Đồng đội" : "Đối thủ");
                ScreenUiTheme.Avatar(row.Find("Avatar"), player.name, IsMe(player));
                bool empty = figures.Empty;
                foreach (var card in new[] { "Shots Card", "Clean Card", "Rate Card", "Errors Card" })
                    row.Show(card, !empty);
                row.Show("Note", empty);
                if (empty)
                {
                    row.Text("Note", player.analysisState == "pending" ? "HLV đang phân tích ván này…" : player.analysisState == "failed"
                        ? "Chưa phân tích được ván này" : "Chưa có thống kê cho ván này");
                    continue;
                }
                row.Text("Shots", figures.Shots.ToString());
                row.Text("Clean", figures.Clean.ToString());
                row.Text("Rate", MatchStatistics.Percent(figures.CleanShare, figures.Errors > 0, figures.Clean > 0));
                row.Text("Errors", figures.Errors.ToString(), figures.Errors > 0 ? Bad : Good);
                foreach (var shot in figures.shots)
                    RenderShot(statsShots.Add("ShotStats"), shot);
            }
        }
        /// <summary>One kind of shot: its name and count, the clean and faulty shares of one bar, and what went wrong.</summary>
        static void RenderShot(UiParts row, ShotStatistics shot)
        {
            row.Text("Shot", shot.title);
            row.Text("Count", shot.shots + " cú");
            float clean = shot.CleanShare;
            var good = (RectTransform)row.Find("Good");
            var bad = (RectTransform)row.Find("Bad");
            good.anchorMax = new Vector2(clean, good.anchorMax.y);
            bad.anchorMin = new Vector2(clean, bad.anchorMin.y);
            // A part narrower than its own 4-unit margin would turn inside out, so a sliver that small is left out.
            good.gameObject.SetActive(clean > .007f);
            bad.gameObject.SetActive(clean < .993f);
            row.Text("Faults", MatchStatistics.Faults(shot), shot.errors > 0 ? ScreenUiTheme.SoftCoral : ScreenUiTheme.Muted);
            row.Text("Rate", MatchStatistics.Percent(clean, shot.errors > 0, shot.Clean > 0));
            row.Text("Errors", shot.errors + " LỖI", shot.errors > 0 ? ScreenUiTheme.SoftCoral : ScreenUiTheme.Muted);
        }
    }
}
