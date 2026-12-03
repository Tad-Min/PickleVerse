// Mục đích tệp: thành phần ghép trận dịch vụ.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Threading.Tasks;

namespace PickleVerse.Multiplayer.Services
{
    public sealed class MatchmakingService : IMatchmakingService
    {
        readonly IMatchmakingBackend backend;
        public IMultiplayerState State => backend;
        /// <summary>Create the matchmaking service from the supplied backend.</summary>
        public MatchmakingService(IMatchmakingBackend backend)
        {
            this.backend = backend;
        }
        /// <summary>Find the matchmaking service.</summary>
        public Task FindAsync() => backend.ExecuteAsync(backend.FindAsync);
        // Cancellation must remain available while another asynchronous action is running.
        /// <summary>Cancel the matchmaking service.</summary>
        public Task CancelAsync() => backend.CancelSearchAsync();
    }
}
