using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse;
using PickleVerse.Multiplayer;
using Services.Interfaces;

namespace API.Controllers;

// Cửa vào HTTP cho tìm trận ranked, trận bot và vòng đời trận online.
// Client gọi các endpoint dưới đây; controller lấy player ID từ JWT, kiểm tra membership
// khi cần rồi chuyển nghiệp vụ xuống IGameMatchService để xử lý Redis/DB và trạng thái trận.
/// <summary>Exposes ranked matchmaking, bot matches, and online match lifecycle operations.</summary>
[ApiController]
[Authorize]
[Route("api/Game")]
public sealed class GameMatchesController(IGameMatchService matches, IMembershipService membership) : ControllerBase
{
    Guid Player => User.GetPlayerId();

    // Dùng cho thao tác có thể tác động đến cả nhóm: xác minh quyền membership của người gọi
    // và các player liên quan xong mới chạy action được truyền vào.
    /// <summary>Run a matchmaking operation after checking membership for the caller and supplied players.</summary>
    async Task<T> MemberAction<T>(Func<Task<T>> action, params Guid[] otherPlayers)
    {
        // Gate membership chạy trước khi action tìm trận/đưa party vào luồng tiếp theo.
        await membership.Require([Player, .. otherPlayers]);
        return await action();
    }

    // Lọc roster thành các UUID người thật để membership service kiểm tra; bot hệ thống
    // không được xem như thành viên cần membership.
    /// <summary>Extract valid human player UUIDs from the first four entries in the requested roster.</summary>
    static Guid[] RosterPlayers(OnlineMatchRequest request) => request.Roster?.members?
        .Take(4).Where(member => member != null && Guid.TryParse(member.id, out _) && !RankedBotAccounts.Contains(member.id))
        .Select(member => Guid.Parse(member.id)).ToArray() ?? [];

    /// <summary>Publish the ranked room so matched players can use its join information.</summary>
    [HttpPost("ranked/room-ready")]
    // Sau khi ghép cặp, host báo phòng đã sẵn sàng để các client nhận thông tin kết nối.
    public Task<RankedSearchTicket> PublishRoom(RankedSearchRequest request) => MemberAction(() => matches.PublishRankedRoom(Player, request));
    /// <summary>Read the player's current ranked search status after verifying membership.</summary>
    [HttpPost("ranked/poll")]
    // Client polling trạng thái hàng đợi; service cũng thử tìm nhóm tương thích và tạo assignment nếu đủ người.
    public Task<RankedSearchTicket> Poll(RankedSearchRequest request) => MemberAction(() => matches.PollRankedSearch(Player, request));
    /// <summary>Start the player's ranked search after checking membership for the requested party.</summary>
    [HttpPost("ranked/search")]
    // Tạo hoặc tiếp tục lượt tìm trận cho party, sau đó trả ticket thể hiện trạng thái tìm/đã ghép.
    public Task<RankedSearchTicket> Search(RankedSearchRequest request) =>
        MemberAction(() => matches.BeginRankedSearch(Player, request), request.Members?.Take(2).ToArray() ?? []);
    /// <summary>Cancel the player's active ranked search and return the resulting ticket.</summary>
    [HttpPost("ranked/cancel")]
    // Hủy lượt tìm hoặc assignment còn đang chờ; service không hủy trận đã chuyển sang Playing.
    public Task<RankedSearchTicket> CancelSearch(RankedSearchRequest request) => matches.CancelRankedSearch(Player, request);
    /// <summary>Request a bot for the authenticated player's eligible ranked search.</summary>
    [HttpPost("ranked/bot")]
    // Gọi sau thời gian chờ dự phòng; service chỉ cấp bot nếu lượt tìm còn hợp lệ và chưa có đối thủ thật.
    public Task<RoomMember> Bot(RankedBotRequest request) => MemberAction(() => matches.AssignRankedBot(Player, request));
    /// <summary>Open a bot match and return the player's pending match state.</summary>
    [HttpPost("match/bot/start")]
    // Tạo bản ghi trận và roster bot, trả snapshot có pendingMatch để client bắt đầu chơi.
    public Task<GameSnapshot> StartBot(MatchStartRequest request) => matches.StartBot(Player, request);
    /// <summary>Record a bot match result and apply eligible progression and rewards.</summary>
    [HttpPost("match/bot/complete")]
    // Gửi kết quả sau trận; service kiểm tra luật/tính hợp lệ, ghi điểm, phần thưởng và kết quả cuối.
    public Task<GameSnapshot> FinishBot(MatchFinishRequest request) => matches.FinishBot(Player, request);
    /// <summary>Open or inspect online match consent without accepting on behalf of the caller.</summary>
    [HttpPost("match/online/offer")]
    // Host đề nghị roster online; endpoint xác minh membership của toàn bộ người thật trong roster.
    public Task<OnlineMatchTicket> OfferOnline(OnlineMatchRequest request) => MemberAction(() => matches.OfferOnline(Player, request), RosterPlayers(request));
    /// <summary>Record the caller's consent for their seat in the proposed online match.</summary>
    [HttpPost("match/online/prepare")]
    // Mỗi người chơi xác nhận ghế của mình; ticket phản ánh tiến độ đồng thuận của roster.
    public Task<OnlineMatchTicket> PrepareOnline(OnlineMatchRequest request) => MemberAction(() => matches.PrepareOnline(Player, request), RosterPlayers(request));
    /// <summary>Move an eligible, accepted online match to the playing state.</summary>
    [HttpPost("match/online/start")]
    // Khi roster đủ điều kiện và đã chấp thuận, chuyển match sang Playing và trả thông tin phòng.
    public Task<OnlineMatchTicket> StartOnline(OnlineMatchRequest request) => MemberAction(() => matches.StartOnline(Player, request), RosterPlayers(request));
    /// <summary>Accept a participant result and finalize the match when the required results agree.</summary>
    [HttpPost("match/online/report")]
    // Nhận báo cáo của từng người chơi; service đối chiếu các báo cáo trước khi chốt kết quả chung.
    public Task<GameSnapshot> ReportOnline(MatchFinishRequest request) => matches.ReportOnline(Player, request);
    /// <summary>Cancel a pending match or process a participant leaving an active online match.</summary>
    [HttpPost("match/online/leave")]
    // Trận đang chuẩn bị có thể bị hủy; trận đang chơi ghi nhận người rời và xử lý timeout/forfeit.
    public Task<GameSnapshot> LeaveOnline(OnlineMatchCommand request) => matches.LeaveOnline(Player, request);
    /// <summary>Update a participant's connection timestamp and check for expired reconnect windows.</summary>
    [HttpPost("match/online/heartbeat")]
    // Client báo còn kết nối; service cập nhật last-seen và có thể kết thúc trận nếu đối thủ quá hạn reconnect.
    public Task<GameSnapshot> HeartbeatOnline(OnlineMatchCommand request) => matches.HeartbeatOnline(Player, request);
}
