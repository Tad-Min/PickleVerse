// Mục đích tệp: thành phần trận đấu HUD.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    public sealed class MatchHud : MonoBehaviour
    {
        public TMP_Text scoreboard, status, timing, selection, modalTitle, modalBody, serveClock, difficultyLabel;
        public GameObject modal, help, touchControls, shotPanel;
        public Button continueButton, restartButton, modeButton;
        public MatchAnnouncements announcements;
        public GameObject resultActions;
        public TMP_Text resultSummary;
        public MatchScoreboard broadcast;
        public MatchHudLayout layout;
        BotMatch match;
        bool helpPaused;
        int shownDifficulty = -1;
        int resultGamesA = -1, resultGamesB = -1;
        MatchPhase modalPhase = (MatchPhase)(-1);
        bool modalPaused;
        int modalPointsA = -1, modalPointsB = -1, modalGamesA = -1, modalGamesB = -1;
        float nextHint;
        string rallyHint = "", driveKey, shownKeys, shownSelection;
        void Start()
        {
            UiInteractionVfx.BindNavigation(this, continueButton);
            UiInteractionVfx.BindNavigation(this, restartButton);
            UiInteractionVfx.BindNavigation(this, modeButton);
        }

        /// <summary>Bind the owner.</summary>
        public void Bind(BotMatch owner)
        {
            match = owner;
            if (broadcast)
                broadcast.SetTeams("BẠN", "BOT", "");
            GameSettings.Changed -= RefreshBindings;
            GameSettings.Changed += RefreshBindings;
            RefreshBindings();
            if (announcements)
            {
                announcements.match = owner;
                announcements.Clear();
            }
            if (!shotPanel && selection)
                shotPanel = selection.transform.parent.gameObject;
            HudActorClearance.Attach(shotPanel, () => match && match.human ? match.human.transform : null);
            if (touchControls)
            {
                MobileTouchPad.Install(touchControls, owner);
                touchControls.SetActive(Application.isMobilePlatform);
            }
        }
        /// <summary>Update the match HUD once per rendered frame and update object visibility.</summary>
        void Update()
        {
            if (!match || match.Rules == null)
                return;
            if (match.Phase == MatchPhase.Cinematic)
                return;
            var rules = match.Rules;
            if (broadcast)
            {
                if (shownDifficulty != match.botDifficulty)
                {
                    shownDifficulty = match.botDifficulty;
                    broadcast.SetTeams("BẠN", "BOT", "ĐẤU MÁY · " + new[] { "DỄ", "VỪA", "KHÓ", "THÍCH ỨNG" }[shownDifficulty]);
                }
                broadcast.SetScores(rules.Points[0], rules.Points[1], rules.Games[0], rules.Games[1], Mathf.Min(3, rules.GameNumber), rules.Server);
                if (match.Phase == MatchPhase.Rally && rules.ExpectedHitter == 0)
                {
                    if (Time.unscaledTime >= nextHint)
                    {
                        nextHint = Time.unscaledTime + .1f;
                        rallyHint = match.PredictContact(match.human.end, true, out _, out var predictedEta, match.human.ContactOffset(new ShotIntent(ShotKind.Drive)).y) ? "Thả " + (match.MouseAim ? "chuột" : driveKey) + " sau " + Mathf.Max(0, predictedEta - .433f).ToString("0.0") + "s" : "";
                    }
                }
                else rallyHint = "";
                var phase = match.Phase;
                broadcast.SetClock(phase == MatchPhase.PreServe ? CourtClockMode.Serve : phase == MatchPhase.Rally ? CourtClockMode.Rally : phase == MatchPhase.MatchOver ? CourtClockMode.Finished : phase == MatchPhase.BetweenGames ? CourtClockMode.Break : CourtClockMode.Waiting, 10 - match.ServeElapsed, rules.Bounces > 0, phase == MatchPhase.PreServe ? (rules.Server == 0 ? "BẠN ĐANG GIAO" : "MÁY ĐANG GIAO") : rallyHint);
            }
            else scoreboard.text = "<color=#83E6CD>BẠN</color>  " + rules.Points[0] + "   :   " + rules.Points[1] + "  <color=#F9BC7A>BOT</color>\n<size=17>GAME " + Mathf.Min(3, rules.GameNumber) + "    •    Số ván thắng " + rules.Games[0] + "–" + rules.Games[1] + "    •    Đấu đơn 1v1</size>";
            status.text = match.Message;
            bool refereeBanner = match.Phase == MatchPhase.Settling || match.Phase == MatchPhase.BetweenPoints || match.Phase == MatchPhase.BetweenGames || match.Phase == MatchPhase.MatchOver;
            status.transform.parent.gameObject.SetActive(!refereeBanner);
            bool results = match.Phase == MatchPhase.MatchOver && !match.Paused && (!announcements || !announcements.Busy) && (!match.victory || match.victory.Ready);
            if (resultActions)
            {
                bool newlyVisible = results && !resultActions.activeSelf;
                resultActions.SetActive(results);
                if (newlyVisible && !string.IsNullOrEmpty(match.CoachingMatchId))
                {
                    // A third button on the CHƠI LẠI / CHỌN CHẾ ĐỘ row, the same height as those buttons, so it never
                    // covers the court or the outcome title (D-10). The row is read from the scene's own layout.
                    var choose = resultActions.transform.Find("ChooseMode") as RectTransform;
                    float bottom = choose ? choose.anchorMin.y : .01f, top = choose ? choose.anchorMax.y : .25f;
                    float left = (choose ? choose.anchorMax.x : .945f) + .02f, width = choose ? (choose.anchorMax.x - choose.anchorMin.x) * .8f : .34f;
                    CoachingSessionView.Attach((RectTransform)resultActions.transform, match.CoachingMatchId, "match", new Vector2(left, bottom), new Vector2(left + width, top));
                }
                if (newlyVisible && UnityEngine.EventSystems.EventSystem.current)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(resultActions.GetComponentInChildren<UnityEngine.UI.Button>().gameObject);
            }
            if (results && resultSummary && (resultGamesA != rules.Games[0] || resultGamesB != rules.Games[1]))
            {
                resultGamesA = rules.Games[0];
                resultGamesB = rules.Games[1];
                resultSummary.text = "BẠN  ·  " + rules.Games[0] + " – " + rules.Games[1];
            }
            bool choosing = !string.IsNullOrEmpty(match.SelectionKeys);
            bool swinging = match.human.Swinging && !string.IsNullOrEmpty(match.ActiveShotKeys);
            string keys = choosing ? match.SelectionKeys : swinging ? match.ActiveShotKeys : "", description = choosing ? match.Selection : swinging ? match.human.Intent.ToString() : "";
            if (keys != shownKeys || description != shownSelection)
            {
                shownKeys = keys;
                shownSelection = description;
                selection.text = keys.Length > 0 ? "<b>" + keys + "</b>\n<size=14>" + description + "</size>" : "";
            }
            if (shotPanel)
                shotPanel.SetActive(!(touchControls && touchControls.activeInHierarchy) && !match.Paused && (choosing || swinging));
            if (timing)
                timing.gameObject.SetActive(false);
            if (!broadcast)
                serveClock.text = match.Phase == MatchPhase.PreServe ? "GIAO BÓNG  " + Mathf.Max(0, 10f - match.ServeElapsed).ToString("0.0") + "s" : match.Phase == MatchPhase.Rally ? (rules.Bounces == 0 ? "BÓNG CHƯA NẢY" : "BÓNG ĐÃ NẢY") : "";
            if (!broadcast && match.Phase == MatchPhase.Rally && rules.ExpectedHitter == 0 && match.PredictContact(match.human.end, true, out _, out var eta, match.human.ContactOffset(new ShotIntent(ShotKind.Drive)).y))
                serveClock.text += "\n<size=16>Thả " + (match.MouseAim ? "chuột" : GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Drive))) + " sau " + Mathf.Max(0, eta - .433f).ToString("0.0") + "s</size>";
            if (!broadcast)
                difficultyLabel.text = "Bot: " + match.BotLabel;
            bool show = !SettingsOverlay.IsOpen && (match.Paused || match.Phase == MatchPhase.Intro);
            modal.SetActive(show);
            if (layout) layout.SetDialog(show ? (RectTransform)modal.transform : null);
            if (!show)
            {
                modalPhase = (MatchPhase)(-1);
                return;
            }
            if (modalPhase == match.Phase && modalPaused == match.Paused && modalPointsA == rules.Points[0] && modalPointsB == rules.Points[1] && modalGamesA == rules.Games[0] && modalGamesB == rules.Games[1])
                return;
            modalPhase = match.Phase;
            modalPaused = match.Paused;
            modalPointsA = rules.Points[0];
            modalPointsB = rules.Points[1];
            modalGamesA = rules.Games[0];
            modalGamesB = rules.Games[1];
            bool intro = match.Phase == MatchPhase.Intro;
            ((RectTransform)modal.transform).sizeDelta = new Vector2(760, 370);
            modalBody.rectTransform.anchoredPosition = new Vector2(0, 6);
            modalBody.rectTransform.sizeDelta = new Vector2(710, 235);
            modalBody.fontSize = 19;
            modalTitle.text = match.Paused ? "TẠM DỪNG" : intro ? "PICKLEVERSE / ĐẤU VỚI MÁY" : "KẾT THÚC GAME";
            modalBody.text = intro
                ? "<b>WASD</b> di chuyển   •   <b>Shift</b> chạy\nGiữ J, K hoặc L để chọn cú đánh. Thả phím để đánh bóng.\nGiữ hai phím cùng lúc để đánh combo.\n\nGiao chéo sân bằng J. Hai cú đầu phải nảy.\nChỉ volley ngoài vùng cấm. Đạt 11 điểm và dẫn 2 điểm để thắng ván.\nThắng 2 trong 3 ván để thắng trận."
                : match.Paused ? "Esc / Enter để tiếp tục\nF1 hướng dẫn"
                : match.Phase == MatchPhase.MatchOver ? "Ván thắng: " + rules.Games[0] + "–" + rules.Games[1] + "\nSố pha bóng: " + match.TotalRallies + " • Pha bóng dài nhất: " + match.LongestRally + " cú\nChơi lại cùng độ khó và bối cảnh đã chọn."
                : "Điểm: " + rules.Points[0] + "–" + rules.Points[1] + "\nEnter để tiếp tục sớm khi máy đồng ý.\nĐổi sân giữa các ván và tại 6 điểm trong ván quyết định.";
            continueButton.GetComponentInChildren<TMP_Text>().text = intro ? "Vào sân / Enter" : "Enter / Tiếp tục";
            ((RectTransform)continueButton.transform).anchoredPosition = new Vector2(-245, 20);
            ((RectTransform)restartButton.transform).anchoredPosition = new Vector2(0, 20);
            continueButton.gameObject.SetActive(match.Phase != MatchPhase.MatchOver);
            restartButton.gameObject.SetActive(!intro);
        }
        /// <summary>Continue the match HUD.</summary>
        public void Continue()
        {
            if (match)
                match.Continue();
        }
        /// <summary>Restart the match HUD.</summary>
        public void Restart()
        {
            if (match)
                match.RestartWithIntro();
        }
        /// <summary>Pause the match HUD.</summary>
        public void Pause()
        {
            if (match)
                match.TogglePause();
        }
        /// <summary>Toggle the help.</summary>
        public void ToggleHelp()
        {
            bool show = !help.activeSelf;
            help.SetActive(show);
            if (show)
            {
                help.transform.SetAsLastSibling();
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
        public void ChooseMode()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("ModeSelection");
        }
        /// <summary>Open the settings.</summary>
        public void OpenSettings()
        {
            if (match)
                SettingsOverlay.Open(match);
        }
        /// <summary>Refresh the bindings.</summary>
        void RefreshBindings()
        {
            // Return the k for match HUD.
            string K(GameAction action) => GameSettings.KeyName(GameSettings.Current.KeyFor(action));
            bool mobile = Application.isMobilePlatform;
            driveKey = mobile ? "DRIVE" : K(GameAction.Drive);
            var text = help ? help.transform.Find("HelpText")?.GetComponent<TMP_Text>() : null;
            if (text)
                text.text = "<size=28><color=#83E6CD>ĐIỀU KHIỂN VÀ LUẬT</color></size>\n\n" +
                                K(GameAction.Forward) + " / " + K(GameAction.Backward) + " / " + K(GameAction.Left) + " / " + K(GameAction.Right) + " di chuyển • " + K(GameAction.Run) + " chạy\n" +
                                GameControls.ShotHelp() + "\n\nHai cú đầu phải nảy. Vô lê và đà vô lê vào vùng cấm vô lê là lỗi.\n" +
                                "Esc cài đặt • " + K(GameAction.Help) + " hướng dẫn";
            if (text && mobile)
                text.text = TouchShotGesture.HelpText;
            if (layout)
                layout.RefreshKeys();
            else
            {
                var helpButton = transform.Find("Help")?.GetComponentInChildren<TMP_Text>();
                if (helpButton)
                    helpButton.text = K(GameAction.Help) + " / Hướng dẫn";
            }
        }
        /// <summary>Clean up the match HUD when Unity destroys the component and update the changed.</summary>
        void OnDestroy()
        {
            GameSettings.Changed -= RefreshBindings;
        }
    }
}

