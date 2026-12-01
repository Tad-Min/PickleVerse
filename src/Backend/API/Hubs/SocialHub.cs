using System.Security.Claims;
using Entities.DTOs;
using Entities.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Services.Interfaces;

namespace API.Hubs;

// SignalR của social: xác thực session trước khi cập nhật presence hoặc gửi whisper.
// Tin nhắn đã lưu được báo cho client bằng event; whisper chỉ gửi realtime khi hai bên đang ở sảnh.
/// <summary>Tracks SignalR presence and authorizes direct real-time messages against the current session.</summary>
[Authorize]
public sealed class SocialHub(ISocialSessionService sessions, IAuthService auth, ISocialDirectService direct) : Hub
{
    Guid Player => Guid.Parse(Context.UserIdentifier!);

    /// <summary>Refresh lobby presence for this SignalR connection after checking its session.</summary>
    public async Task Presence()
    {
        await Validate();
        await sessions.Touch(Player, Context.ConnectionId);
    }

    /// <summary>Send a lobby whisper after verifying the caller's session and connection presence.</summary>
    public async Task Whisper(Guid recipient, string body)
    {
        await Validate();
        if (!(await sessions.Connections(Player)).Contains(Context.ConnectionId, StringComparer.Ordinal))
            throw new HubException("Bạn cần ở sảnh để thì thầm.");
        try { await direct.Whisper(Player, recipient, body); }
        catch (AppException error) { throw new HubException(error.Message); }
    }

    /// <summary>Confirm the hub connection still has an active game session or close the connection.</summary>
    async Task Validate()
    {
        if (Context.User?.FindFirstValue("access_scope") == "game" &&
            int.TryParse(Context.User.FindFirstValue("auth_version"), out var version) &&
            await auth.ValidateSessionAsync(Player, version))
            return;
        Context.Abort();
        throw new HubException("Phiên đăng nhập không còn hiệu lực.");
    }

    /// <summary>Remove the SignalR connection's presence when the client disconnects.</summary>
    public override Task OnDisconnectedAsync(Exception? exception) =>
        Guid.TryParse(Context.UserIdentifier, out var player) ? sessions.Leave(player, Context.ConnectionId) : Task.CompletedTask;
}

/// <summary>Publishes social event notifications to players through SignalR.</summary>
public sealed class SocialEvents(IHubContext<SocialHub> hub, ISocialSessionService sessions) : ISocialEvents
{
    // Event này chỉ báo hội thoại có thay đổi sau khi message đã được lưu; client tải nội dung qua API history.
    /// <summary>Notify both conversation participants that a direct message has changed.</summary>
    public Task Message(Guid recipient, SocialMessageItem message) =>
        hub.Clients.Users(recipient.ToString(), message.SenderId.ToString()).SendAsync("MessageChanged", message.ConversationId);

    /// <summary>Deliver a lobby whisper to the recipient's active connections while both players are present.</summary>
    public async Task Whisper(Guid sender, Guid recipient, SocialWhisper message)
    {
        var targets = await sessions.Connections(recipient);
        if (targets.Length == 0 || (await sessions.Connections(sender)).Length == 0)
            throw new NotFoundException("Người chơi không còn ở sảnh.");
        await hub.Clients.Clients(targets).SendAsync("WhisperReceived", message);
    }
}
