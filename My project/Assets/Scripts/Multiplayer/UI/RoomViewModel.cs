// Mục đích tệp: thành phần phòng khung nhìn mô hình.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using PickleVerse.Multiplayer.Services;

namespace PickleVerse.Multiplayer.UI
{
    /// <summary>Pure UI policy shared by the view and tests.</summary>
    public static class RoomViewModel
    {
        /// <summary>Check whether the state allows start custom.</summary>
        public static bool CanStartCustom(IMultiplayerState state)
        {
            var members = state.Members();
            return state.Custom && !state.CustomStartBlocked && state.IsCaptain && !state.Busy && state.State == FlowState.WaitingRoom &&
                members.All(m => m.team >= 0 && m.team <= 1) &&
                members.Count(m => m.team == 0) >= 1 && members.Count(m => m.team == 1) >= 1 &&
                members.Count(m => m.team == 0) <= (int)state.Mode && members.Count(m => m.team == 1) <= (int)state.Mode;
        }
        /// <summary>Play the label.</summary>
        public static string PlayLabel(IMultiplayerState state)
        {
            if (state.Searching)
                return "Hủy";
            if (state.Busy || state.State == FlowState.Menu)
                return "Đang kết nối…";
            if (!state.Custom)
                return "Tìm trận";
            return state.IsCaptain ? "Bắt đầu" : "Chờ chủ phòng";
        }
    }
}
