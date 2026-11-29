using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Multiplayer;
using PickleVerse.Replays;
namespace Services.Interfaces;

public interface IRoomInvitationService
{
    /// <summary>Validate and refresh lobby presence, register an eligible hosted room, and return pending incoming invitations.</summary>
    Task<LobbyPresenceReply> Publish(Guid self, LobbyPresenceRequest input);
    /// <summary>Return the normalized room code's region when the room can be resolved.</summary>
    Task<RoomJoinInfo> JoinInfo(string code);
    /// <summary>Read a page of invite-eligible friends with presence, room membership, and pending invitation status.</summary>
    Task<InvitableFriendsPage> List(Guid self, string? query, int offset);
    /// <summary>Validate the friendship and live room state before saving a pending invitation.</summary>
    Task<RoomInvitation> Send(Guid self, SendRoomInvitationRequest input);
    /// <summary>Accept or decline an invitation after rechecking the recipient, sender, and room capacity.</summary>
    Task<RoomInvitation> Respond(Guid self, string id, bool accept);
}
