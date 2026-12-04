// Mục đích tệp: thành phần trực tuyến trận đấu kết quả.
// Nhóm chức năng: khai báo mô hình dữ liệu và hợp đồng dùng chung trong game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using PickleVerse.Progression;

namespace PickleVerse.Multiplayer
{
    [Serializable]
    public sealed class OnlineMatchResult
    {
        public string onlineId;
        public MatchResult result;
        public bool? replayReady;
    }

}
