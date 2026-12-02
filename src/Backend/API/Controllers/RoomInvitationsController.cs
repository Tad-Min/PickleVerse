using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleVerse.Multiplayer;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes room presence, eligible friends, join lookup, and invitations.</summary>
[ApiController]
[Authorize]
[Route("api/Game/lobby")]
public sealed class RoomInvitationsController(IRoomInvitationService invitations, IMembershipService membership) : ControllerBase
{
    Guid Player => User.GetPlayerId();
    /// <summary>Publish the signed-in player's current lobby presence and return lobby updates.</summary>
    [HttpPost("presence")]
    public Task<LobbyPresenceReply> Presence(LobbyPresenceRequest request) => invitations.Publish(Player, request);
    /// <summary>List friends eligible for invitations, filtered by optional search text.</summary>
    [HttpGet("friends")]
    public Task<InvitableFriendsPage> Friends(string? q = null, int offset = 0) => invitations.List(Player, q, offset);
    /// <summary>Read the room's join details after verifying the player's membership.</summary>
    [HttpGet("rooms/{code}")]
    public async Task<RoomJoinInfo> JoinInfo(string code)
    {
        // Membership gate -> chỉ sau khi đủ quyền mới đọc thông tin vào phòng.
        await membership.Require(Player);
        return await invitations.JoinInfo(code);
    }
    /// <summary>Send the selected friend a room invitation after the applicable membership checks.</summary>
    [HttpPost("invitations")]
    public async Task<RoomInvitation> Send(SendRoomInvitationRequest request)
    {
        // Kiểm tra người gửi và (nếu nhận diện được) người nhận trước khi tạo invitation.
        if (Guid.TryParse(request.PlayerId, out var friend)) await membership.Require(Player, friend);
        else await membership.Require(Player);
        return await invitations.Send(Player, request);
    }
    /// <summary>Accept or decline the invitation, checking membership before accepting.</summary>
    [HttpPost("invitations/{id}/respond")]
    public async Task<RoomInvitation> Respond(string id, RespondRoomInvitationRequest request)
    {
        // Chấp nhận cần membership; từ chối lời mời không yêu cầu gói thành viên.
        if (request.Accept) await membership.Require(Player);
        return await invitations.Respond(Player, id, request.Accept);
    }
}
