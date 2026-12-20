// Mục đích tệp: hiển thị giao diện thi đấu trực tuyến và cập nhật thông tin trận.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using PickleVerse.LocalMatch;
using PickleVerse.Settings;
namespace PickleVerse.Multiplayer
{
    public sealed class MultiplayerCourtUI : MonoBehaviour, ISettingsHost, ISettingsLeaveConfirmation, IMatchTouchShotReceiver
    {
        public static MultiplayerCourtUI Instance { get; private set; }
        public MatchHudView view;
        public GameObject touchControls;
        public MultiplayerCinematic cinematic;
        [SerializeField] SurrenderPanel surrender;
        public MultiplayerResultScreen resultScreen { get; set; }
        /// <summary>The HUD of a running match is on screen, with its buttons in the top right corner.</summary>
        public static bool HudShown => Instance && Instance.view && Instance.view.Panel.Find("Hud").gameObject.activeInHierarchy;
        public MatchAnnouncements announcements => view ? view.Announcements : null;
        public MatchScoreboard broadcast => view ? view.Scoreboard : null;
        public bool EndAnnouncementReceived { get; private set; }
        public bool EndAnnouncementFinished { get; private set; }
        public SurrenderPanel Surrender => surrender;
        /// <summary>An answer box is open, so mouse controls give the cursor back for its buttons.</summary>
        public bool PointerWanted => surrender && surrender.NeedsPointer || announcements && announcements.OnBreak;
        NetworkPlayer localOwner;
        NetworkMatch displayedMatch;
        int displayedTeam = -1;
        string matchType = "Trực tuyến", matchStatus = "";
        Unity.Collections.FixedString512Bytes statusValue;
        float pausedSince = -1;
        const float ReconnectSeconds = 30;
        bool localInputPaused;
        public int TouchShotMask { get; set; }
        public bool TouchShotsEnabled => !InputBlocked && localOwner && localOwner.TouchShotsEnabled;
        public bool TouchServing => localOwner && localOwner.TouchServing;
        /// <summary>Commit the touch shot.</summary>
        public void CommitTouchShot(int mask)
        {
            if (TouchShotsEnabled)
                localOwner.CommitTouchShot(mask);
        }
        public Vector2 TouchMovement { get; set; }
        public bool TouchRun { get; set; }
        public bool InputBlocked => PickleVerse.Settings.SceneLoading.IsBlocking || cinematic && (cinematic.OwnsPose || cinematic.HasOutcome) || localInputPaused || view && view.RulesOpen || resultScreen && resultScreen.IsVisible;
        public bool IsGameplay => true;
        public bool IsPaused => localInputPaused;
        public bool CanSignOut => false;
        public string LeaveConfirmation => "Rời trận multiplayer và về đại sảnh? Nếu trận chưa kết thúc, đội của bạn sẽ bị xử thua; host rời sẽ kết thúc phiên.";
        /// <summary>Reset the multiplayer court UI state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Instance = null;
        }
        /// <summary>Initialize the multiplayer court UI when Unity loads the component and update the instance.</summary>
        void Awake()
        {
            Instance = this;
        }
        /// <summary>Show the announcement.</summary>
        public void ShowAnnouncement(string title, string detail, float duration, AnnouncementTone tone = AnnouncementTone.Neutral, Action started = null)
        {
            bool ending = title == "KẾT THÚC TRẬN ĐẤU" || title == "GAME, MATCH!";
            if (ending && EndAnnouncementReceived)
                return;
            if (ending)
                EndAnnouncementReceived = true;
            if (GameEnd.IsMatch(title) && NetworkMatch.Instance && NetworkMatch.Instance.IsSpawned)
            {
                announcements.EnqueueBreak(BreakOf(NetworkMatch.Instance, GameEnd.Match(title).Groups[1].Value), BreakSeconds);
                return;
            }
            announcements.Enqueue(title, detail, tone, duration, started: started,
                finished: ending ? () => EndAnnouncementFinished = true : (Action)null);
        }
        // The server goes on 4.2 s after a game; the call before this card takes 1.9 s of them.
        const float BreakSeconds = 2;
        static readonly System.Text.RegularExpressions.Regex GameEnd = new System.Text.RegularExpressions.Regex(@"^(?:GAME|VÁN) (\d) KẾT THÚC$");
        GameBreak BreakOf(NetworkMatch match, string game)
        {
            bool first = displayedTeam != 1;
            int own = first ? match.ScoreA : match.ScoreB, rival = first ? match.ScoreB : match.ScoreA;
            bool team = match.Roster != null && match.Roster.mode == PlayMode.Doubles;
            return new GameBreak
            {
                won = own > rival, title = (own > rival ? team ? "ĐỘI BẠN THẮNG VÁN " : "BẠN THẮNG VÁN " : "ĐỐI THỦ THẮNG VÁN ") + game,
                own = team ? "Đội bạn" : SideName(match, displayedTeam), rival = team ? "Đối thủ" : SideName(match, 1 - displayedTeam), ownPoints = own, rivalPoints = rival,
                next = "ĐỔI SÂN, CHUẨN BỊ VÁN TIẾP THEO", games = $"Số ván thắng {(first ? match.GamesA : match.GamesB)} : {(first ? match.GamesB : match.GamesA)}", skippable = match.IsServer
            };
        }
        /// <summary>Ensure the end announcement is initialized for use.</summary>
        public void EnsureEndAnnouncement(string detail)
        {
            if (!EndAnnouncementReceived)
                ShowAnnouncement("KẾT THÚC TRẬN ĐẤU", detail, 2.1f, AnnouncementTone.Success);
        }
        /// <summary>Start the multiplayer court UI after Unity has initialized the scene and update object visibility.</summary>
        void Start()
        {
            var panel = view.Panel;
            panel.Click("Settings", OpenSettings);
            foreach (string help in new[] { "Help", "Close Rules", "Close Rules X" })
                panel.Click(help, ToggleHelp);
            panel.Click("Surrender", LeaveClicked);
            panel.Click("Reconnect Leave", LeaveClicked);
            panel.Click("Return", ReturnClicked);
            panel.Click("Ready", ReturnClicked);
            panel.Text("Ready Label", "VÁN TIẾP");
            foreach (var button in view.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                UiInteractionVfx.BindNavigation(view, button);
                // Enter and Space must not press a button again during a rally.
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            }
            foreach (var control in GetComponentsInChildren<TouchControl>(true))
            {
                control.match = null;
                control.Input = this;
            }
            if (touchControls)
            {
                MobileTouchPad.Install(touchControls, this);
                touchControls.SetActive(Application.isMobilePlatform);
            }
            HudActorClearance.Attach(panel.Find("Shot Cue").gameObject, () =>
            {
                var local = NetworkPlayer.All.FirstOrDefault(p => p && p.IsLocalHuman);
                return local && local.Actor ? local.Actor.transform : null;
            });
        }
        /// <summary>Leave the clicked.</summary>
        void LeaveClicked()
        {
            if (cinematic && cinematic.HasOutcome) return;
            var app = MultiplayerApp.Instance;
            if (!app)
            {
                SceneManager.LoadScene("PlayMultiplayer");
                return;
            }
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            if (app.Searching)
                _ = app.ExecuteAsync(() => app.CancelSearchAsync());
            else if (app.State == FlowState.Reconnecting)
                surrender.AskLeave(() => _ = app.ExecuteAsync(() => app.LeaveGameAsync()));
            else
                surrender.Ask(NetworkMatch.Instance);
        }
        /// <summary>Return to the clicked.</summary>
        void ReturnClicked()
        {
            if (cinematic && cinematic.HasOutcome) return;
            var app = MultiplayerApp.Instance;
            if (!app)
            {
                SceneManager.LoadScene("PlayMultiplayer");
                return;
            }
            var match = NetworkMatch.Instance;
            if (match && match.IsSpawned && match.Finished && resultScreen && !resultScreen.IsVisible)
            {
                resultScreen.Open();
                return;
            }
            if (match && match.IsSpawned && match.BetweenGames && !match.Finished)
            {
                if (match.IsServer && !app.Busy)
                    match.RequestNextGame();
                return;
            }
            _ = app.ExecuteAsync(() => app.ReturnToRoomAsync("Trận đã kết thúc."));
        }
        /// <summary>Clean up the multiplayer court UI when Unity destroys the component and unregister a UI event listener.</summary>
        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            ClearTouch();
        }
        /// <summary>Update the multiplayer court UI once per rendered frame and cancel its pending work.</summary>
        void Update()
        {
            bool readKeys = !PickleVerse.Settings.SceneLoading.IsBlocking && Keyboard.current != null && (Application.isFocused || InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus);
            bool hasOutcome = cinematic && cinematic.HasOutcome;
            if (readKeys && !hasOutcome && (!resultScreen || !resultScreen.IsVisible) && !SettingsOverlay.IsOpen && !SettingsOverlay.Loading)
            {
                if (GameControls.Pressed(GameAction.Settings))
                {
                    if (surrender && surrender.CanCancel)
                        surrender.Cancel();
                    else
                        OpenSettings();
                }
                else if (GameControls.Pressed(GameAction.Help))
                    ToggleHelp();
            }
            var app = MultiplayerApp.Instance;
            var match = NetworkMatch.Instance;
            bool hasMatch = match && match.IsSpawned;
            if (hasMatch && match.Finished && !EndAnnouncementReceived)
                EnsureEndAnnouncement(match.Status.ToString());
            var panel = view.Panel;
            surrender.Refresh(hasMatch ? match : null, SettingsOverlay.IsOpen || hasOutcome || cinematic && cinematic.OwnsPose
                || view.RulesOpen || resultScreen && resultScreen.IsVisible);
            if (cinematic && (cinematic.OwnsPose || hasOutcome && !hasMatch))
            {
                view.SetCue(false, "", "");
                panel.Show("Reconnect", false);
                return;
            }

            bool nextGame = hasMatch && match.BetweenGames && !match.Finished && match.IsServer;
            if (!localOwner || !localOwner.IsSpawned)
            {
                localOwner = null;
                foreach (var player in NetworkPlayer.All)
                    if (player.IsLocalHuman)
                    {
                        localOwner = player;
                        break;
                    }
            }
            if (hasMatch && (displayedMatch != match || displayedTeam != (localOwner ? localOwner.Team : 0)))
            {
                displayedMatch = match;
                displayedTeam = localOwner ? localOwner.Team : 0;
                matchType = MatchType(match);
                statusValue = default;
                matchStatus = "";
                broadcast.SetTeams(BroadcastName(match, displayedTeam, localOwner), BroadcastName(match, 1 - displayedTeam, null), matchType);
            }
            if (hasMatch && !statusValue.Equals(match.Status))
            {
                statusValue = match.Status;
                matchStatus = statusValue.ToString();
            }
            // NGO can despawn the match before the court UI is unloaded.
            bool ended = hasMatch ? match.Finished : !app || (!app.Searching && app.State != FlowState.Reconnecting);
            if (hasMatch)
            {
                int game = Mathf.Clamp(match.GamesA + match.GamesB + (match.BetweenGames || match.Finished ? 0 : 1), 1, 3);
                bool first = displayedTeam == 0;
                broadcast.SetScores(first ? match.ScoreA : match.ScoreB, first ? match.ScoreB : match.ScoreA, first ? match.GamesA : match.GamesB, first ? match.GamesB : match.GamesA, game, match.ServerTeam == displayedTeam ? 0 : 1);
                broadcast.SetServer(match.Roster != null && match.Roster.mode == PlayMode.Doubles ? match.ServerNumber : 0);
                broadcast.SetClock(match.Finished ? CourtClockMode.Finished : match.BetweenGames ? CourtClockMode.Break : match.WaitingServe ? CourtClockMode.Serve : match.Ball.live ? CourtClockMode.Rally : CourtClockMode.Waiting, 10 - match.ServeElapsed, match.Bounces > 0);
            }
            string notice = !app ? "Chưa có phiên thi đấu." : app.Searching ? app.Notice + "  " + app.Elapsed : !hasMatch || app.State == FlowState.Reconnecting ? app.Notice : matchStatus;
            view.SetNotice(notice, !hasMatch || !match.Paused && !(announcements.Busy || match.BetweenPoints || match.BetweenGames || match.Finished));

            bool searching = app && app.Searching, reconnecting = app && app.State == FlowState.Reconnecting, playing = !hasOutcome && !ended && (!hasMatch || match.Started);
            panel.Show("Surrender", playing);
            panel.Show("Surrender Key", playing);
            panel.Text("Surrender Key", searching ? "Hủy" : reconnecting ? SurrenderText.LeaveButton : SurrenderText.Button);
            // The break card has its own button for the host; this one is for a match that ended without a result.
            bool back = !hasOutcome && (nextGame && !announcements.Busy || ended && !(hasMatch && match.Finished && announcements.Busy));
            panel.Show("Return", back);
            panel.Press("Return").interactable = !app || !app.Busy;
            panel.Text("Return Label", nextGame ? "VÁN TIẾP" : "VỀ PHÒNG");

            var owner = localOwner;
            bool choosing = owner && !string.IsNullOrEmpty(owner.SelectionKeys), swinging = owner && owner.Actor && owner.Actor.Swinging && !string.IsNullOrEmpty(owner.ActiveShotKeys);
            view.SetCue(!(touchControls && touchControls.activeInHierarchy) && !InputBlocked && !SettingsOverlay.IsOpen && hasMatch && !match.Paused && !match.Finished && (choosing || swinging),
                choosing ? owner.SelectionKeys : swinging ? owner.ActiveShotKeys : "", choosing ? owner.Selection : swinging ? owner.Actor.Intent.ToString() : "");

            bool waiting = hasMatch && match.Paused;
            if (!waiting)
                pausedSince = -1;
            else if (pausedSince < 0)
                pausedSince = Time.unscaledTime;
            panel.Show("Reconnect", waiting && !SettingsOverlay.IsOpen && !view.RulesOpen);
            if (waiting)
            {
                float left = Mathf.Max(0, ReconnectSeconds - (Time.unscaledTime - pausedSince));
                panel.Text("Reconnect Note", matchStatus);
                panel.Fill("Reconnect Time", left / ReconnectSeconds);
                panel.Text("Reconnect Left", $"Còn {Mathf.CeilToInt(left)} giây");
            }
        }
        /// <summary>Broadcast the name.</summary>
        static string BroadcastName(NetworkMatch match, int team, NetworkPlayer local)
        {
            var members = match.Roster?.members.Where(m => m.team == team).ToArray();
            if (members == null || members.Length == 0)
                return team == 0 ? "ĐỘI A" : "ĐỘI B";
            return string.Join("\n", members.Select(m => (m.name ?? "Người chơi") + (local && m.id == local.Identity.ToString() && members.Length > 1 ? " (bạn)" : "")));
        }
        static string SideName(NetworkMatch match, int team) =>
            match.Roster?.members.FirstOrDefault(m => m.team == team)?.name ?? (team == 0 ? "Đội A" : "Đội B");
        /// <summary>Return the match type for multiplayer court UI.</summary>
        static string MatchType(NetworkMatch match)
        {
            var roster = match.Roster;
            if (roster == null)
                return "TRỰC TUYẾN";
            int a = roster.members.Count(m => m.team == 0), b = roster.members.Count(m => m.team == 1);
            return roster.custom ? $"PHÒNG RIÊNG {a}V{b}" : roster.mode == PlayMode.Doubles ? "TRỰC TUYẾN 2V2" : "XẾP HẠNG 1V1";
        }
        /// <summary>Clear the touch.</summary>
        public void ClearTouch()
        {
            TouchShotMask = 0;
            TouchMovement = Vector2.zero;
            TouchRun = false;
        }
        /// <summary>Set whether the multiplayer court UI is paused.</summary>
        public void SetPaused(bool paused)
        {
            localInputPaused = paused;
            ClearTouch();
        }
        /// <summary>Open the settings.</summary>
        public void OpenSettings()
        {
            ClearTouch();
            SettingsOverlay.Open(this);
        }
        /// <summary>Toggle the help.</summary>
        public void ToggleHelp()
        {
            ClearTouch();
            view.ShowRules(!view.RulesOpen, true);
        }
        public void CloseHelp() => view.ShowRules(false, true);
        /// <summary>Return to room.</summary>
        public void ReturnToRoom()
        {
            ReturnClicked();
        }
        /// <summary>Choose the mode.</summary>
        public void ChooseMode()
        {
            var app = MultiplayerApp.Instance;
            if (!app)
            {
                SceneManager.LoadScene("PlayMultiplayer");
                return;
            }
            _ = app.ExecuteAsync(async () =>
            {
                await app.LeaveGameAsync();
                await app.LeaveRoomAsync();
                await app.SelectModeAsync(PlayMode.Singles);
            });
        }
        /// <summary>Return to menu.</summary>
        public void LeaveToMenu()
        {
            var app = MultiplayerApp.Instance;
            if (!app)
                return;
            _ = app.ExecuteAsync(async () =>
            {
                if (SettingsOverlay.IsOpen)
                {
                    SettingsOverlay.Close(true);
                    while (SettingsOverlay.Loading)
                        await Task.Yield();
                }
                await app.LeaveGameAsync();
                await app.LeaveRoomAsync();
                SceneManager.LoadScene("Menu");
            });
        }
        /// <summary>Complete the settings host callback. Account sign-out is handled outside the court.</summary>
        public Task SignOutAsync() => Task.CompletedTask;
    }
}
