// Mục đích tệp: các mảnh của HUD trong trận, dùng chung cho trận với bot và trận trực tuyến.
// Nhóm chức năng: giao diện trong trận. Dựng sẵn trong Prefabs/UI/Match Hud.prefab; mã ở đây đổ chữ và bật tắt từng mảnh, luật và mạng ở nơi khác.
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>Score board, coach note, shot cue, help board and the cards that cover the court.</summary>
    [RequireComponent(typeof(MatchAnnouncements))]
    public sealed class MatchHudView : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the prefab.")]
        public RectTransform safeArea;
        UiParts panel;
        MatchScoreboard scoreboard;
        MatchAnnouncements announcements;
        string notice = "", tip = "";
        float tipUntil;
        bool noticeAllowed = true;

        /// <summary>The named pieces of the panel.</summary>
        public UiParts Panel => panel ? panel : panel = safeArea.GetComponent<UiParts>();
        public MatchScoreboard Scoreboard => scoreboard ? scoreboard : scoreboard = Panel.Get<MatchScoreboard>("Scoreboard");
        public MatchAnnouncements Announcements => announcements ? announcements : announcements = GetComponent<MatchAnnouncements>();
        public bool RulesOpen => Panel.Find("Rules").gameObject.activeSelf;

        void OnEnable()
        {
            GameSettings.Changed += RefreshKeys;
            RefreshKeys();
        }
        void OnDisable() => GameSettings.Changed -= RefreshKeys;

        // ---- coach note
        /// <summary>The line under the score board. It steps aside while the referee speaks.</summary>
        public void SetNotice(string text, bool allowed)
        {
            notice = text ?? "";
            noticeAllowed = allowed;
            ShowNotice();
        }
        /// <summary>A short advice of the coach that takes the line for a moment; an empty one ends it.</summary>
        public void ShowTip(string text)
        {
            tip = text ?? "";
            tipUntil = tip.Length > 0 ? Time.unscaledTime + 3 : 0;
            ShowNotice();
        }
        void ShowNotice()
        {
            string text = Time.unscaledTime < tipUntil ? tip : notice;
            Panel.Show("Notice Tape", noticeAllowed && text.Length > 0);
            var label = Panel.Label("Notice");
            if (label.text != text)
                label.text = text;
        }

        // ---- shot cue
        string cueKeys, cueName;
        /// <summary>Keys and name of the shot being charged or played.</summary>
        public void SetCue(bool visible, string keys, string description)
        {
            Panel.Show("Shot Cue", visible);
            if (!visible || keys == cueKeys && description == cueName)
                return;
            cueKeys = keys;
            cueName = description;
            Panel.Text("Cue Keys", keys);
            Panel.Text("Cue Name", description);
        }

        // ---- help
        public void ShowRules(bool visible, bool online)
        {
            Panel.Show("Rules", visible);
            Panel.Show("Online Note", online);
        }
        static string Key(GameAction action)
        {
            string name = GameSettings.KeyName(GameSettings.Current.KeyFor(action));
            return name == "Escape" ? "Esc" : name;
        }
        /// <summary>Write the player's own keys on the HUD and on the help board.</summary>
        public void RefreshKeys()
        {
            bool touch = Application.isMobilePlatform, mouse = GameControls.MouseAim;
            Panel.Text("Settings Key", touch ? "" : Key(GameAction.Settings));
            Panel.Text("Help Key", touch ? "" : Key(GameAction.Help));
            Panel.Text("Skip Key", touch ? "" : Key(GameAction.Continue));
            Panel.Show("Keyboard Help", !touch);
            Panel.Show("Touch Help", touch);
            Panel.Text("Touch Text", TouchShotGesture.HelpText);
            foreach (var action in new[] { GameAction.Forward, GameAction.Left, GameAction.Backward, GameAction.Right, GameAction.Run })
                Panel.Text("Key " + action, Key(action));
            Shot("Drive", 1, mouse ? "TRÁI" : Key(GameAction.Drive), mouse ? "ĐÁNH MẠNH" : "DRIVE", mouse ? "Đánh bạt, vô lê, đập bóng" : "Đánh bạt, giao bóng");
            Shot("Dink", 2, mouse ? "PHẢI" : Key(GameAction.Dink), mouse ? "ĐÁNH MỀM" : "DINK", mouse ? "Bóng ngắn, bỏ nhỏ" : "Bóng ngắn qua lưới");
            Shot("Volley", 3, mouse ? "GIỮA" : Key(GameAction.Volley), mouse ? "ĐẶT LẠI ĐÍCH" : "VÔ LÊ", mouse ? "Đưa đích ngắm về giữa sân" : "Chặn bóng trên không");
            Panel.Text("Shot Help", mouse ? "Di chuột để ngắm điểm rơi, giữ nút để nạp lực, thả để vung vợt."
                : $"Giữ để nạp lực, thả để đánh.\n{Key(GameAction.Drive)} + {Key(GameAction.Dink)} là bỏ nhỏ, {Key(GameAction.Drive)} + {Key(GameAction.Volley)} là đập bóng.");
        }
        void Shot(string key, int row, string button, string title, string about)
        {
            Panel.Text("Key " + key, button);
            Panel.Text("Shot " + row, title);
            Panel.Text("About " + row, about);
        }

        // ---- break between games
        public void ShowBreak(GameBreak pause)
        {
            Panel.Show("Break Win Tape", pause.won);
            Panel.Show("Break Lose Tape", !pause.won);
            Panel.Text(pause.won ? "Break Win Title" : "Break Lose Title", pause.title);
            Panel.Text("Break Own", pause.ownPoints.ToString(), pause.won ? ScreenUiTheme.Ink : ScreenUiTheme.Faded);
            Panel.Text("Break Rival", pause.rivalPoints.ToString(), pause.won ? ScreenUiTheme.Faded : ScreenUiTheme.Ink);
            Panel.Text("Break Own Name", pause.own);
            Panel.Text("Break Rival Name", pause.rival);
            Panel.Text("Break Next", pause.next);
            Panel.Text("Break Games", pause.games);
            Panel.Show("Ready", pause.skippable);
            Panel.Show("Break", true);
        }
        public void HideBreak() => Panel.Show("Break", false);

        // ---- players walking in
        /// <summary>Name tapes of one side during the opening walk; null hides them.</summary>
        public void ShowEntrance(string side, params (string name, string rank, Color colour)[] players)
        {
            Panel.Show("Intro", true);
            Panel.Text("Intro Side", side ?? "");
            for (int i = 0; i < 2; i++)
            {
                // Off and on again, so the tape slides in for every new player.
                Panel.Show("Player " + (i + 1), false);
                if (side == null || i >= players.Length)
                    continue;
                var tape = Panel.Part("Player " + (i + 1));
                tape.Text("Name", players[i].name);
                tape.Text("Rank", players[i].rank, players[i].colour);
                tape.Picture("Rank Ball").color = players[i].colour;
                Panel.Show("Player " + (i + 1), true);
            }
        }
        /// <summary>Yellow banner for a win, blue for a loss.</summary>
        public void SetBanner(string banner, bool won, string title)
        {
            Panel.Show(banner + " Win", won);
            Panel.Show(banner + " Lose", !won);
            Panel.Text(banner + " Title", title, won ? ScreenUiTheme.Ink : ScreenUiTheme.Text);
        }
    }
}
