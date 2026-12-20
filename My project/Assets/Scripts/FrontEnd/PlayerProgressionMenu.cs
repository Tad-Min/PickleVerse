// Mục đích tệp: hiển thị tiến trình, lịch sử trận và thông tin phát triển của người chơi.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Bảng được dựng sẵn trong Prefabs/UI/Profile Panel.prefab; mã ở đây chỉ đổ dữ liệu và nhận thao tác.
using System;
using System.Linq;
using PickleVerse.Multiplayer;
using PickleVerse.Progression;
using PickleVerse.Replays;
using PickleVerse.Services;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    public sealed partial class PlayerProgressionMenu : MonoBehaviour
    {
        public Button profileButton, missionsButton, careerButton, progressionButton;
        public TMP_Text menuName, menuLevel, menuRank, menuInitial, wallet;
        public Image menuRankBall;
        [Tooltip("Root of the Profile Panel prefab.")]
        public RectTransform modal;

        enum View { Profile, Achievements, Daily, Weekly, Training, History }
        static readonly string[] Pages = { "Profile", "Achievement", "Mission", "Training", "History" };
        static readonly string[] Tabs = { "Profile Tab", "Achievement Tab", "Mission Tab", "Training Tab", "History Tab" };
        View view;
        UiParts panel;
        UiRows achievements, missions, matches;
        GameObject priorSelection;
        CanvasGroup menuInteraction;
        bool priorMenuInteraction = true, opened, claiming;
        double nextTick;
        int menuRequest;
        public bool IsOpen => opened;

        static int PageOf(View view) => view switch
        {
            View.Profile => 0,
            View.Achievements => 1,
            View.Daily or View.Weekly => 2,
            View.Training => 3,
            _ => 4
        };

        /// <summary>Connect the lobby buttons and the authored panel.</summary>
        void Awake()
        {
            if (!progressionButton)
                progressionButton = GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "BtnProgression");
            if (progressionButton)
            {
                progressionButton.interactable = true;
                progressionButton.onClick.AddListener(OpenTrainingProgress);
            }
            profileButton.onClick.AddListener(OpenProfile);
            missionsButton.onClick.AddListener(OpenMissions);
            careerButton.onClick.AddListener(OpenCareer);
            var menuRoot = transform.Find("HomeSafeArea");
            if (menuRoot)
            {
                menuInteraction = menuRoot.GetComponent<CanvasGroup>();
                if (!menuInteraction)
                    menuInteraction = menuRoot.gameObject.AddComponent<CanvasGroup>();
            }
            BindPanel();
            ProgressionRuntime.Changed += Refresh;
            Close();
            Refresh();
        }
        void BindPanel()
        {
            panel = modal.Find("SafeArea/Window").GetComponent<UiParts>();
            achievements = new UiRows(panel.Part("Achievement Row"));
            missions = new UiRows(panel.Part("Mission Row"));
            matches = new UiRows(panel.Part("Match Row"));
            BindTraining();
            BindMatchDetail();
            BindIdentity();
            var views = new[] { View.Profile, View.Achievements, View.Daily, View.Training, View.History };
            for (int i = 0; i < Tabs.Length; i++)
            {
                var target = views[i];
                panel.Click(Tabs[i], () => Open(target));
                UiInteractionVfx.BindNavigation(this, panel.Press(Tabs[i]));
            }
            panel.Click("Daily", () => Open(View.Daily));
            panel.Click("Weekly", () => Open(View.Weekly));
            panel.Click("Close", Close);
            panel.Click("Bonus Claim", () => Claim(view == View.Daily ? "DailyBonus" : "WeeklyBonus"));
        }
        /// <summary>Clean up the player progression menu when Unity destroys the component and release the owned resource.</summary>
        void OnDestroy()
        {
            ResetHistoryReplayRequests(false);
            ProgressionRuntime.Changed -= Refresh;
            FrontEndModalInput.Release(this);
        }
        /// <summary>Update the player progression menu once per rendered frame and refresh the identity actions.</summary>
        void Update()
        {
            if (!opened)
                return;
            RefreshIdentityActions();
#if !UNITY_SERVER
            if (ModerationOverlay.IsOpen)
                return;
#endif
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (renameDialog.gameObject.activeSelf) CloseRename();
                else if (DetailOpen) BackToHistory();
                else Close();
            }
            if (Time.realtimeSinceStartupAsDouble >= nextTick)
            {
                nextTick = Time.realtimeSinceStartupAsDouble + 1;
                if (view == View.Daily || view == View.Weekly)
                    UpdateCountdown();
                if (view == View.Profile && ProgressionRuntime.Exists)
                    panel.Text("Active Time", Duration(ProgressionRuntime.Instance.Player.activeSeconds));
                if (view == View.History)
                    CheckPendingHistoryReplays();
            }
        }
        /// <summary>Open the profile.</summary>
        public void OpenProfile() => Open(View.Profile);
        /// <summary>Open the missions.</summary>
        public void OpenMissions() => Open(View.Daily);
        /// <summary>Open the training progress.</summary>
        public void OpenTrainingProgress() => Open(View.Training);
        /// <summary>Open the career.</summary>
        public void OpenCareer() => Open(View.History);

        /// <summary>Open the next.</summary>
        async void Open(View next)
        {
            GetComponent<OfflineSocialMenu>()?.Close();
            if (!FrontEndModalInput.TryAcquire(this))
                return;
            if (!opened)
            {
                priorSelection = EventSystem.current?.currentSelectedGameObject;
                if (menuInteraction)
                {
                    priorMenuInteraction = menuInteraction.interactable;
                    menuInteraction.interactable = false;
                }
            }
            opened = true;
            view = next;
            HideMatchDetail();
            panel.Text("Feedback", "");
            int request = ++menuRequest;
            int accountVersion = AccountRuntime.Ensure().Account.SessionVersion;
            bool Current() => this && opened && menuRequest == request && AccountRuntime.Ensure().Account.SessionVersion == accountVersion;
            ResetHistoryReplayRequests(next == View.History && AccountRuntime.Ensure().Account.IsSignedIn);
            if (next == View.Training) ResetCoachingSummary();
            modal.SetAsLastSibling();
            ShowPage();
            Refresh();
            modal.GetComponent<UiModalPresentation>().Show();
            EventSystem.current?.SetSelectedGameObject(panel.Press("Close").gameObject);
            if (replayRequests != null)
                replayRefresh = RefreshHistoryReplaysAsync();
            try
            {
                await ProgressionRuntime.Instance.ReloadAsync();
            }
            catch (Exception error)
            {
                if (Current())
                    panel.Text("Feedback", "Không tải được dữ liệu mới: " + error.Message);
            }
        }
        /// <summary>Close the player progression menu and update object visibility.</summary>
        public void Close()
        {
            ResetHistoryReplayRequests(false);
            if (!modal)
                return;
            if (renameDialog)
                CloseRename();
            opened = false;
            menuRequest++;
            HideMatchDetail();
            // AccountScreen can close an authored menu before this component's Awake.
            var presentation = modal.GetComponent<UiModalPresentation>();
            if (presentation)
                presentation.Hide();
            else modal.gameObject.SetActive(false);
            FrontEndModalInput.Release(this);
            if (menuInteraction)
                menuInteraction.interactable = priorMenuInteraction;
            if (EventSystem.current && priorSelection && priorSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(priorSelection);
        }

        /// <summary>Show the page, the note and the paddle of the current view.</summary>
        void ShowPage()
        {
            int page = PageOf(view);
            for (int i = 0; i < Pages.Length; i++)
            {
                panel.Show(Pages[i] + " Page", i == page);
                panel.Show(Pages[i] + " Note", i == page);
                panel.Press(Tabs[i]).GetComponentInChildren<PaddleButton>(true).chosen = i == page;
            }
            panel.Text("Title", view switch
            {
                View.Profile => "Hồ sơ",
                View.Achievements => "Thành tựu",
                View.Daily or View.Weekly => "Nhiệm vụ",
                View.Training => "Luyện tập",
                _ => "Lịch sử thi đấu"
            });
            panel.Text("Subtitle", view switch
            {
                View.Profile => "Thống kê và tiến trình",
                View.Training => "Thành thạo kỹ thuật, lỗi thường gặp, tiếp tục luyện",
                View.History => "20 trận gần nhất, giờ Việt Nam",
                _ => ""
            });
            var list = page == 0 ? null : panel.Find(Pages[page] + " Page").GetComponentInChildren<ScrollRect>(true);
            if (list)
                list.verticalNormalizedPosition = 1;
        }
        /// <summary>Refresh the player progression menu state.</summary>
        public void Refresh()
        {
            if (!Application.isPlaying || !ProgressionRuntime.Exists)
                return;
            var player = ProgressionRuntime.Instance.Player;
            menuName.text = player.playerName;
            menuLevel.text = $"CẤP {player.level}";
            string rank = EloPolicy.Rank(player.elo);
            if (menuRank)
            {
                menuRank.text = $"{rank} {player.elo}";
                menuRank.color = ScreenUiTheme.RankColor(rank);
            }
            if (menuRankBall)
                menuRankBall.color = ScreenUiTheme.RankColor(rank);
            if (menuInitial)
                menuInitial.text = string.IsNullOrEmpty(player.playerName) ? "P" : player.playerName.Substring(0, 1);
            wallet.text = $"<color=#8FE9D8>TOKENPAD</color>  {player.coins:N0}    <color=#E8CD9E>ELITE TOKEN</color>  {player.gems:N0}";
            if (opened)
                Render(player, ProgressionRuntime.Instance.Engine);
        }
        /// <summary>Render the p.</summary>
        void Render(PlayerProfile player, ProgressionEngine engine)
        {
            RenderIdentity(player);
            switch (view)
            {
                case View.Profile: RenderProfile(player); break;
                case View.Achievements: RenderAchievements(player, engine); break;
                case View.Training: RenderTraining(player); break;
                case View.History: RenderHistory(player); break;
                default: RenderMissions(player, engine); break;
            }
        }
        void RenderIdentity(PlayerProfile player)
        {
            RefreshIdentityActions();
            string rank = EloPolicy.Rank(player.elo), id = (player.id ?? "").Replace("-", "").ToUpperInvariant();
            panel.Text("Player Name", player.playerName);
            panel.Text("Player Id", id.Length > 8 ? id.Substring(0, 8) : id);
            ScreenUiTheme.Avatar(panel.Find("Avatar"), player.playerName, true);
            panel.Text("Rank", rank);
            panel.Picture("Rank Ball").color = ScreenUiTheme.RankColor(rank);
            panel.Text("Elo", $"{player.elo:N0} Elo");
            panel.Text("Level", $"Cấp {player.level}");
            panel.Text("Xp", $"{player.levelXp:N0} / {player.NextLevelXp:N0} XP");
            panel.Fill("Xp Bar", player.levelXp / (float)player.NextLevelXp);
            panel.Text("Tokens", player.coins.ToString("N0"));
            panel.Text("Elite", player.gems.ToString("N0"));
        }
        void RenderProfile(PlayerProfile player)
        {
            panel.Text("Active Time", Duration(player.activeSeconds));
            panel.Text("Total Xp", player.totalXp.ToString("N0") + " XP");
            panel.Text("Wins", player.wins.ToString("N0"));
            panel.Text("Losses", player.losses.ToString("N0"));
            panel.Text("Win Rate", player.WinRate.ToString("0") + "%");
            panel.Text("Best Streak", player.lifetime.bestStreak.ToString("N0"));
            panel.Text("Best Days", (player.dailyStreak?.best ?? 0).ToString("N0"));
            RenderRankRoad(player.elo);
            var recent = player.history.Take(3).ToArray();
            panel.Show("Recent Empty", recent.Length == 0);
            for (int i = 0; i < 3; i++)
            {
                panel.Show("Recent " + (i + 1), i < recent.Length);
                if (i >= recent.Length)
                    continue;
                var row = panel.Part("Recent " + (i + 1));
                var match = recent[i];
                bool won = match.outcome == MatchOutcome.Won;
                foreach (string piece in new[] { "Won", "Won Text" }) row.Show(piece, won);
                foreach (string piece in new[] { "Lost", "Lost Text" }) row.Show(piece, !won);
                row.Text("Lost Text", match.outcome == MatchOutcome.Interrupted ? "DỪNG" : "THUA");
                row.Text("Score", $"{match.gamesWon} : {match.gamesLost}");
                row.Text("Opponent", Opponents(match));
                row.Text("Time", When(match.endedUtcTicks));
                WriteDelta(row, match.eloDelta);
            }
        }
        /// <summary>Show how far the player is on the way through the ranks.</summary>
        void RenderRankRoad(int elo)
        {
            var floors = EloPolicy.RankFloors;
            int now = Array.FindLastIndex(floors, floor => elo >= floor);
            for (int i = 0; i < floors.Length; i++)
            {
                panel.Find("Road " + i).localScale = Vector3.one * (i == now ? 1.55f : 1);
                panel.Label("Road Name " + i).color = i == now ? ScreenUiTheme.Text : ScreenUiTheme.Muted;
            }
            bool top = now == floors.Length - 1;
            panel.Text("Next Rank", top ? "Bạn đang ở hạng cao nhất" : $"Còn {floors[now + 1] - elo:N0} Elo nữa để lên {EloPolicy.Rank(floors[now + 1])}");
            var marker = (RectTransform)panel.Find("Road Marker");
            float from = ((RectTransform)panel.Find("Road " + now)).anchoredPosition.x, to = top ? from : ((RectTransform)panel.Find("Road " + (now + 1))).anchoredPosition.x;
            float way = top ? 0 : (elo - floors[now]) / (float)(floors[now + 1] - floors[now]);
            marker.anchoredPosition = new Vector2(Mathf.Lerp(from, to, way), marker.anchoredPosition.y);
            panel.Text("Road Marker Elo", elo.ToString("N0"));
        }
        /// <summary>A length of time the way people say it: 38 giờ 01, or 12 phút.</summary>
        static string Duration(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours:N0} giờ {time.Minutes:00}" : $"{time.Minutes} phút";
        }
        static string Opponents(MatchResult match) => string.Join(", ", match.opponents.Select(player => player.name));
        static void WriteDelta(UiParts row, int delta) =>
            row.Text("Delta", $"{delta:+0;-0;0} Elo", delta > 0 ? ScreenUiTheme.Gold : ScreenUiTheme.Muted);
        /// <summary>Time of a match in Vietnam, with the last two days written as words.</summary>
        static string When(long utcTicks)
        {
            var time = new DateTime(utcTicks, DateTimeKind.Utc).AddHours(7);
            int days = (DateTime.UtcNow.AddHours(7).Date - time.Date).Days;
            return days == 0 ? time.ToString("'Hôm nay' HH:mm") : days == 1 ? time.ToString("'Hôm qua' HH:mm") : time.ToString("dd/MM  HH:mm");
        }

        void RenderAchievements(PlayerProfile player, ProgressionEngine engine)
        {
            var definitions = engine.Config.definitions.Where(d => d.scope == ProgressScope.Achievement).ToArray();
            int done = definitions.Count(d => engine.Progress(player, d) >= d.target);
            panel.Text("Subtitle", $"{done} trên {definitions.Length} đã hoàn thành");
            panel.Text("Opened", $"{done} / {definitions.Length}");
            achievements.Clear();
            foreach (var definition in definitions)
            {
                var row = achievements.Add(definition.id);
                bool ready = WriteProgress(row, player, engine, definition, out bool claimed);
                string icon = definition.metric switch
                {
                    ProgressMetric.Matches or ProgressMetric.BotMatches or ProgressMetric.HumanMatches => "Icon History",
                    ProgressMetric.Points or ProgressMetric.Returns or ProgressMetric.Serves => "Icon Target",
                    ProgressMetric.BestStreak => "Icon Fire",
                    _ => "Icon Trophy"
                };
                foreach (string name in new[] { "Icon Trophy", "Icon History", "Icon Target", "Icon Fire" })
                    row.Show(name, name == icon);
                row.Picture(icon).color = ready || claimed ? ScreenUiTheme.Text : ScreenUiTheme.Muted;
                row.Show("Claim", ready && !claimed);
                row.Show("Done", claimed);
            }
        }
        void RenderMissions(PlayerProfile player, ProgressionEngine engine)
        {
            bool daily = view == View.Daily;
            var scope = daily ? ProgressScope.Daily : ProgressScope.Weekly;
            ScreenUiTheme.Selection(panel.Press("Daily"), daily);
            ScreenUiTheme.Selection(panel.Press("Weekly"), !daily);
            int count = engine.Count(scope), completed = engine.Completed(player, scope);
            var reward = daily ? engine.Config.dailyBonus : engine.Config.weeklyBonus;
            bool claimed = ProgressionEngine.Period(player, scope).bonusClaimed, full = count > 0 && completed == count;
            panel.Fill("Bonus Bar", count == 0 ? 0 : completed / (float)count);
            panel.Text("Bonus Count", $"{completed} / {count}");
            panel.Text("Bonus Coins", reward.coins.ToString("N0"));
            panel.Text("Bonus Xp", $"+{reward.xp} XP");
            var bonus = panel.Press("Bonus Claim");
            bonus.GetComponentInChildren<TMP_Text>(true).text = claimed ? "ĐÃ NHẬN" : full ? "NHẬN" : "CHƯA ĐỦ";
            bonus.interactable = full && !claimed;
            missions.Clear();
            foreach (var definition in engine.Config.definitions.Where(d => d.scope == scope))
            {
                var row = missions.Add(definition.id);
                bool ready = WriteProgress(row, player, engine, definition, out bool taken);
                row.Show("Check", ready || taken);
                row.Label("Title").color = taken ? ScreenUiTheme.Muted : ScreenUiTheme.Text;
                row.Show("Claim", ready && !taken);
                row.Show("State", !ready || taken);
                row.Text("State", taken ? "Đã nhận" : "Chưa đạt");
            }
            RenderStreak(player.dailyStreak);
            UpdateCountdown();
        }
        void RenderStreak(DailyStreakData streak)
        {
            int current = streak?.current ?? 0;
            bool played = streak != null && streak.days.Contains(ProgressionEngine.DayKey(DateTime.UtcNow));
            panel.Text("Streak", $"Chuỗi {current} ngày");
            panel.Text("Streak Info", (played ? "Đã chơi hôm nay. " : "Hôm nay chưa chơi. ") + $"Dài nhất {streak?.best ?? 0} ngày.");
            // Seven balls: one per day of the running week of the streak.
            int lit = current == 0 ? 0 : (current - 1) % 7 + 1;
            for (int i = 0; i < 7; i++)
                panel.Picture("Day " + (i + 1)).color = i < lit ? Color.white : new Color(.45f, .47f, .46f, .55f);
        }
        /// <summary>Fill in the goal, its bar and its reward. Returns whether the goal is reached.</summary>
        bool WriteProgress(UiParts row, PlayerProfile player, ProgressionEngine engine, ProgressDefinition definition, out bool claimed)
        {
            long progress = engine.Progress(player, definition);
            bool done = progress >= definition.target;
            claimed = engine.Claimed(player, definition);
            row.Text("Title", definition.title);
            row.Fill("Bar", progress / (float)definition.target);
            row.Picture("Bar").color = done ? ScreenUiTheme.Gold : ScreenUiTheme.Text;
            row.Text("Count", $"{Math.Min(progress, definition.target):N0} / {definition.target:N0}");
            row.Text("Coins", definition.reward.coins.ToString("N0"));
            row.Text("Xp", $"+{definition.reward.xp} XP");
            row.Click("Claim", () => Claim(definition.id));
            return done;
        }
        /// <summary>Claim the player progression menu.</summary>
        async void Claim(string id)
        {
            if (claiming)
                return;
            claiming = true;
            try
            {
                await ProgressionRuntime.Instance.ClaimAsync(id);
            }
            catch (Exception error)
            {
                if (this)
                    panel.Text("Feedback", "Nhận thưởng: " + error.Message);
            }
            finally
            {
                claiming = false;
            }
        }
        /// <summary>Update the countdown.</summary>
        void UpdateCountdown()
        {
            bool daily = view == View.Daily;
            var utc = DateTime.UtcNow;
            var left = ProgressionEngine.NextReset(daily ? ProgressScope.Daily : ProgressScope.Weekly, utc) - utc;
            panel.Text("Subtitle", $"Làm mới sau {(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}" + (daily ? ", mỗi ngày lúc 07:00" : ", mỗi tuần lúc 07:00 thứ Hai"));
        }

        void RenderHistory(PlayerProfile player)
        {
            panel.Text("Matches", $"{player.history.Count} trận");
            panel.Text("Matches Info", $"{player.wins:N0} thắng, {player.losses:N0} thua từ trước tới nay");
            panel.Show("History Empty", player.history.Count == 0);
            historyReplayRows.Clear();
            matches.Clear();
            foreach (var match in player.history)
            {
                var row = matches.Add("Match " + match.id);
                bool won = match.outcome == MatchOutcome.Won;
                row.Show("Won", won);
                row.Show("Lost", !won);
                row.Text("Own Games", match.gamesWon.ToString(), won ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
                row.Text("Other Games", match.gamesLost.ToString(), won ? ScreenUiTheme.Faded : ScreenUiTheme.Ink);
                row.Text("Outcome", match.OutcomeLabel, won ? ScreenUiTheme.Gold : ScreenUiTheme.SoftCoral);
                row.Text("Opponent", Opponents(match));
                row.Text("Time", match.KindLabel.Replace(" · ", " ") + "   " + new DateTime(match.endedUtcTicks, DateTimeKind.Utc).AddHours(7).ToString("dd/MM/yyyy  HH:mm"));
                WriteDelta(row, match.eloDelta);
                row.Click("Detail", () => OpenMatchDetail(match));
                BindHistoryReplay(match, row.Press("Replay"), row.Press("Replay").transform.Find("Label").GetComponent<TMP_Text>());
            }
        }
        /// <summary>Play the history replay.</summary>
        void PlayHistoryReplay(MatchResult result)
        {
            var list = panel.Get<ScrollRect>("History List");
            float prior = list.verticalNormalizedPosition;
            Close();
            ReplayLaunch.Select(result.playerId, result.id, () =>
            {
                PickleVerse.Shop.LobbyNavigation.ReturnToLobby();
                StartCoroutine(RestoreHistory(prior));
            });
            PickleVerse.Shop.LobbyNavigation.OpenReplay();
        }
        /// <summary>Restore the history.</summary>
        System.Collections.IEnumerator RestoreHistory(float position)
        {
            yield return null;
            while (PickleVerse.Shop.LobbyNavigation.IsBusy)
                yield return null;
            OpenCareer();
            panel.Get<ScrollRect>("History List").verticalNormalizedPosition = position;
        }
    }
}
