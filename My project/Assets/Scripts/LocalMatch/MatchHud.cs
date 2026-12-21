// Mục đích tệp: đổ dữ liệu trận đấu với bot lên HUD.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các mảnh giao diện nằm trong MatchHudView (Prefabs/UI/Match Hud.prefab).
using PickleVerse.Progression;
using PickleVerse.Rules;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    public sealed class MatchHud : MonoBehaviour
    {
        static readonly string[] Levels = { "DỄ", "VỪA", "KHÓ", "THÍCH ỨNG" };
        public MatchHudView view;
        public GameObject touchControls;
        BotMatch match;
        bool helpPaused;
        int shownDifficulty = -1;
        float nextHint, played;
        string rallyHint = "", driveKey = "";
        public MatchAnnouncements announcements => view ? view.Announcements : null;
        public static string LevelName(int difficulty) => Levels[Mathf.Clamp(difficulty, 0, Levels.Length - 1)];
        static string PlayerName
        {
            get
            {
                string name = ProgressionRuntime.Exists ? ProgressionRuntime.Instance.Player?.playerName : null;
                return string.IsNullOrWhiteSpace(name) ? "BẠN" : name;
            }
        }

        void Awake()
        {
            var panel = view.Panel;
            panel.Click("Settings", OpenSettings);
            foreach (string help in new[] { "Help", "Close Rules", "Close Rules X" })
                panel.Click(help, ToggleHelp);
            panel.Click("Continue", Continue);
            panel.Click("Restart", SecondChoice);
            panel.Click("Play Again", Restart);
            panel.Click("Pause Modes", ChooseMode);
            panel.Click("Choose Mode", ChooseMode);
            panel.Click("Ready", () => announcements.SkipBreak());
            panel.Click("Skip Intro", () => match.opening.Skip());
            foreach (var button in view.GetComponentsInChildren<Button>(true))
            {
                UiInteractionVfx.BindNavigation(view, button);
                // Enter and Space play the match; they must not press a button of the HUD again.
                if (button.name == "Settings" || button.name == "Help")
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            panel.Show("Surrender", false);
            panel.Show("Surrender Key", false);
        }
        /// <summary>Bind the owner.</summary>
        public void Bind(BotMatch owner)
        {
            match = owner;
            shownDifficulty = -1;
            GameSettings.Changed -= RefreshBindings;
            GameSettings.Changed += RefreshBindings;
            RefreshBindings();
            announcements.match = owner;
            announcements.Clear();
            HudActorClearance.Attach(view.Panel.Find("Shot Cue").gameObject, () => match && match.human ? match.human.transform : null);
            if (touchControls)
            {
                MobileTouchPad.Install(touchControls, owner);
                touchControls.SetActive(Application.isMobilePlatform);
            }
        }
        void Update()
        {
            if (!match || match.Rules == null)
                return;
            if (match.Phase == MatchPhase.Cinematic || match.Phase == MatchPhase.Intro)
                played = 0;
            if (match.Phase == MatchPhase.Cinematic)
            {
                view.Panel.Show("Pause", false);
                return;
            }
            if (!match.Paused && match.Phase != MatchPhase.MatchOver)
                played += Time.deltaTime;
            var rules = match.Rules;
            ShowScore(rules);
            bool referee = match.Phase == MatchPhase.Settling || match.Phase == MatchPhase.BetweenPoints || match.Phase == MatchPhase.BetweenGames || match.Phase == MatchPhase.MatchOver;
            bool intro = match.Phase == MatchPhase.Intro, pause = !SettingsOverlay.IsOpen && !view.RulesOpen && (match.Paused || intro);
            view.SetNotice(match.Message, !referee && !pause && !announcements.Busy);
            ShowResult(rules);

            bool choosing = !string.IsNullOrEmpty(match.SelectionKeys), swinging = match.human.Swinging && !string.IsNullOrEmpty(match.ActiveShotKeys);
            view.SetCue(!(touchControls && touchControls.activeInHierarchy) && !match.Paused && (choosing || swinging),
                choosing ? match.SelectionKeys : match.ActiveShotKeys, choosing ? match.Selection : match.human.Intent.ToString());

            if (pause)
                ShowPause(match.Paused ? Sheet.Paused : match.Starting ? Sheet.Starting : match.StartError.Length > 0 ? Sheet.Failed : Sheet.Ready);
            view.Panel.Show("Pause", pause);
        }
        enum Sheet { None, Starting, Ready, Failed, Paused }
        Sheet sheet;
        /// <summary>One sheet of paper for the start of a match, a server that does not answer, and a pause.</summary>
        void ShowPause(Sheet next)
        {
            if (sheet == next)
                return;
            sheet = next;
            var panel = view.Panel;
            bool paused = next == Sheet.Paused, failed = next == Sheet.Failed;
            panel.Text("Pause Title", paused ? "TẠM DỪNG" : failed ? "CHƯA VÀO ĐƯỢC TRẬN" : "ĐẤU VỚI BOT");
            panel.Text("Pause Note", paused ? "Nghỉ một chút, trận đấu chờ bạn." : failed ? match.StartError : "Thắng 2 trên 3 ván, mỗi ván 11 điểm và cách 2. Giao bóng chéo sân.");
            panel.Text("Continue Label", paused ? "TIẾP TỤC" : failed ? "THỬ LẠI" : next == Sheet.Starting ? "ĐANG CHUẨN BỊ" : "VÀO SÂN");
            panel.Press("Continue").interactable = next != Sheet.Starting;
            panel.Text("Restart Label", paused ? "CHƠI LẠI" : "LUẬT CHƠI");
        }
        void ShowScore(SinglesRules rules)
        {
            var board = view.Scoreboard;
            if (shownDifficulty != match.botDifficulty)
            {
                shownDifficulty = match.botDifficulty;
                board.SetTeams(PlayerName, "BOT " + LevelName(shownDifficulty), "ĐẤU VỚI BOT");
            }
            board.SetScores(rules.Points[0], rules.Points[1], rules.Games[0], rules.Games[1], Mathf.Min(3, rules.GameNumber), rules.Server);
            if (match.Phase == MatchPhase.Rally && rules.ExpectedHitter == 0)
            {
                if (Time.unscaledTime >= nextHint)
                {
                    nextHint = Time.unscaledTime + .1f;
                    rallyHint = match.PredictContact(match.human.end, true, out _, out var eta, match.human.ContactOffset(new ShotIntent(ShotKind.Drive)).y)
                        ? "Thả " + (match.MouseAim ? "chuột" : driveKey) + " sau " + Mathf.Max(0, eta - .433f).ToString("0.0") + " s" : "";
                }
            }
            else rallyHint = "";
            var phase = match.Phase;
            board.SetClock(phase == MatchPhase.PreServe ? CourtClockMode.Serve : phase == MatchPhase.Rally ? CourtClockMode.Rally : phase == MatchPhase.MatchOver ? CourtClockMode.Finished
                : phase == MatchPhase.BetweenGames ? CourtClockMode.Break : CourtClockMode.Waiting, 10 - match.ServeElapsed, rules.Bounces > 0, rallyHint);
        }
        void ShowResult(SinglesRules rules)
        {
            bool results = match.Phase == MatchPhase.MatchOver && !match.Paused && !SettingsOverlay.IsOpen && !announcements.Busy && (!match.victory || match.victory.Ready);
            var panel = view.Panel;
            if (panel.Find("Bot Result").gameObject.activeSelf == results)
                return;
            if (results)
            {
                bool won = rules.Winner == 0;
                view.SetBanner("Result Banner", won, won ? "THẮNG" : "THUA");
                panel.Text("Result Bot", "ĐẤU VỚI BOT " + LevelName(match.botDifficulty));
                panel.Text("Result Own", rules.Games[0].ToString(), won ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
                panel.Text("Result Rival", rules.Games[1].ToString(), won ? ScreenUiTheme.Faded : ScreenUiTheme.Ink);
                panel.Text("Rallies", match.TotalRallies.ToString());
                panel.Text("Longest", match.LongestRally + " cú");
                panel.Text("Duration", played < 60 ? Mathf.RoundToInt(played) + " giây" : Mathf.RoundToInt(played / 60) + " phút");
                bool coached = !string.IsNullOrEmpty(match.CoachingMatchId);
                panel.Show("Coach", coached);
                if (coached)
                    CoachingSessionView.Bind(panel.Press("Coach"), match.CoachingMatchId, "match");
            }
            panel.Show("Bot Result", results);
            if (results && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(panel.Press("Play Again").gameObject);
        }
        /// <summary>Continue the match, or end the break between two games.</summary>
        public void Continue()
        {
            if (!match || match.Starting)
                return;
            if (match.Phase == MatchPhase.Intro && match.StartError.Length > 0)
                match.RestartWithIntro();
            else match.Continue();
        }
        /// <summary>The second button of the sheet: the rules before the match, a new match from the pause.</summary>
        void SecondChoice()
        {
            if (match && match.Paused)
                Restart();
            else ToggleHelp();
        }
        /// <summary>Play the match again from its opening.</summary>
        public void Restart()
        {
            if (match)
                match.RestartWithIntro();
        }
        /// <summary>The help board pauses a match that was running, and only that one.</summary>
        public void ToggleHelp()
        {
            bool show = !view.RulesOpen;
            view.ShowRules(show, false);
            if (show)
            {
                helpPaused = match && !match.Paused;
                if (helpPaused)
                    match.TogglePause();
            }
            else if (helpPaused && match && match.Paused)
            {
                match.TogglePause();
                helpPaused = false;
            }
        }
        /// <summary>Choose the mode.</summary>
        public void ChooseMode() => UnityEngine.SceneManagement.SceneManager.LoadScene("ModeSelection");
        /// <summary>Open the settings.</summary>
        public void OpenSettings()
        {
            if (match)
                SettingsOverlay.Open(match);
        }
        void RefreshBindings() => driveKey = Application.isMobilePlatform ? "DRIVE" : GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Drive));
        void OnDestroy() => GameSettings.Changed -= RefreshBindings;
    }
}
