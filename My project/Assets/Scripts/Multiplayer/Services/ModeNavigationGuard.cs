// Mục đích tệp: thành phần Mode điều hướng Guard.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
namespace PickleVerse.Multiplayer.Services
{
    /// <summary>Owns the lifetime of callbacks from one room-page visit.</summary>
    public sealed class ModeNavigationGuard
    {
        public int Epoch { get; private set; }
        public bool Leaving { get; private set; }
        /// <summary>Open the mode navigation guard.</summary>
        public void Open()
        {
            Leaving = false;
        }
        /// <summary>Check whether the epoch matches the current condition.</summary>
        public bool IsCurrent(int epoch) => !Leaving && epoch == Epoch;
        /// <summary>Return to the invalidate.</summary>
        public async Task ReturnAsync(Action invalidate, Func<Task> cancel, Func<Task> leaveMatch, Func<Task> leaveRoom, Action navigate)
        {
            if (Leaving)
                return;
            Leaving = true;
            Epoch++;
            try
            {
                invalidate();
                await cancel();
                await leaveMatch();
                await leaveRoom();
                navigate();
            }
            catch
            {
                Leaving = false;
                throw;
            }
        }
    }
}
