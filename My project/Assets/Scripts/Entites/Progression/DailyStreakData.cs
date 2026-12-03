// Mục đích tệp: thành phần Daily Streak dữ liệu.
// Nhóm chức năng: khai báo mô hình dữ liệu và hợp đồng dùng chung trong game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
namespace PickleVerse.Progression
{
    [Serializable]
    public sealed class DailyStreakData
    {
        public int version = 1, current, best;
        public long enabledUtcTicks;
        public string lastDay = "";
        public List<string> days = new List<string>();
    }
}
