// Mục đích tệp: bảng điểm trong trận, dùng chung cho trận với bot và trận trực tuyến.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Settings
{
    public enum CourtClockMode { Waiting, Serve, Rally, Break, Finished }

    /// <summary>The score board of every match. Rules and networking stay in their own controllers.</summary>
    [RequireComponent(typeof(UiParts))]
    public sealed class MatchScoreboard : MonoBehaviour
    {
        const float ServeSeconds = 10, Hurry = 3;
        const int GamesToWin = 2;
        int gameNumber = -1, serving = -2, tenth = -1, serverNumber = -1;
        readonly int[] games = { -1, -1 };
        CourtClockMode clockMode = (CourtClockMode)(-1);
        bool bounced;
        UiParts parts;
        UiParts Parts => parts ? parts : parts = GetComponent<UiParts>();
        public int Serving => serving;
        public CourtClockMode ClockMode => clockMode;

        /// <summary>Set the names; two players of one side come on two lines.</summary>
        public void SetTeams(string first, string second, string description)
        {
            SetName("Name 1", first);
            SetName("Name 2", second);
            Set("Context", description);
        }
        void SetName(string piece, string name)
        {
            Set(piece, name);
            // One name stands on the line of the score; two names are centred in the row.
            Parts.Label(piece).verticalAlignment = name.Contains("\n") ? TMPro.VerticalAlignmentOptions.Geometry : TMPro.VerticalAlignmentOptions.Capline;
        }
        public void SetScores(int a, int b, int gamesA, int gamesB, int number, int server)
        {
            Parts.Get<HudScoreDigit>("Points 1").SetValue(a);
            Parts.Get<HudScoreDigit>("Points 2").SetValue(b);
            SetGames(0, gamesA);
            SetGames(1, gamesB);
            if (gameNumber != number)
            {
                gameNumber = number;
                Set("Game", "VÁN " + number);
            }
            if (serving == server)
                return;
            serving = server;
            for (int side = 0; side < 2; side++)
            {
                Parts.Show("Serving " + (side + 1), server == side);
                Parts.Picture("Row " + (side + 1)).color = server == side ? ScreenUiTheme.CarbonLight : ScreenUiTheme.Carbon;
            }
        }
        void SetGames(int side, int won)
        {
            if (games[side] == won)
                return;
            games[side] = won;
            for (int i = 0; i < GamesToWin; i++)
                Parts.Show($"Game {side + 1}{i + 1}", i < won);
        }
        /// <summary>First or second server of a doubles side, written on the ball; 0 leaves the ball plain.</summary>
        public void SetServer(int number)
        {
            if (serverNumber == number)
                return;
            serverNumber = number;
            Set("Serve Number 1", number > 0 ? number.ToString() : "");
            Set("Serve Number 2", number > 0 ? number.ToString() : "");
        }
        public void SetClock(CourtClockMode mode, float seconds = 0, bool hasBounced = false, string detail = "")
        {
            if (mode != clockMode || hasBounced != bounced)
            {
                clockMode = mode;
                bounced = hasBounced;
                tenth = -1;
                Set("Phase", mode == CourtClockMode.Serve ? "GIAO BÓNG" : mode == CourtClockMode.Rally ? hasBounced ? "ĐÃ NẢY" : "CHỜ NẢY"
                    : mode == CourtClockMode.Break ? "NGHỈ GIỮA VÁN" : mode == CourtClockMode.Finished ? "KẾT THÚC" : "CHUẨN BỊ");
                Parts.Show("Clock Bar Groove", mode == CourtClockMode.Serve);
                Parts.Show("Clock", mode == CourtClockMode.Serve);
                Parts.Show("Detail", mode != CourtClockMode.Serve);
            }
            Set("Detail", detail);
            if (mode != CourtClockMode.Serve)
                return;
            int tick = Mathf.CeilToInt(Mathf.Max(0, seconds) * 10);
            if (tick == tenth)
                return;
            tenth = tick;
            var clock = Parts.Label("Clock");
            clock.SetText("{0:0}.{1:0} s", (float)(tick / 10), (float)(tick % 10));
            clock.color = Parts.Picture("Clock Bar").color = seconds <= Hurry ? ScreenUiTheme.SoftCoral : ScreenUiTheme.Gold;
            Parts.Fill("Clock Bar", seconds / ServeSeconds);
        }
        void Set(string key, string value)
        {
            var label = Parts.Label(key);
            if (label.text != value)
                label.text = value;
        }
    }
}
