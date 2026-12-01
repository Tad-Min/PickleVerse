using Entities.DTOs;
using Repositories.Caching;
using Services.Interfaces;

namespace Services.Implementations;

// Adapter giữa API/SignalR và Redis: giữ presence kết nối realtime, đồng thời lưu grant
// phát video ngắn hạn để URL video không cần đưa JWT dài hạn vào query string.
/// <summary>Handles social presence and grants through the underlying Redis repository.</summary>
public sealed class SocialSessionService(SocialPresenceRepository presence) : ISocialSessionService
{
    /// <summary>Refresh the player's presence for one SignalR connection.</summary>
    public Task Touch(Guid player, string connectionId) => presence.Touch(player, connectionId);
    /// <summary>Remove one disconnected SignalR connection from the player's presence.</summary>
    public Task Leave(Guid player, string connectionId) => presence.Clear(player, connectionId);
    /// <summary>List the player's active social connection identifiers.</summary>
    public Task<string[]> Connections(Guid player) => presence.Connections(player);
    /// <summary>Store a temporary video grant for the specific player, authentication version, and post.</summary>
    public Task GrantVideo(string token, SocialVideoAccess access) =>
        presence.GrantVideo(token, new(access.PlayerId, access.AuthVersion, access.PostId));
    /// <summary>Read the playback grant associated with the supplied video token.</summary>
    public async Task<SocialVideoAccess?> ReadVideoGrant(string token)
    {
        var grant = await presence.ReadVideoGrant(token);
        return grant == null ? null : new(grant.PlayerId, grant.AuthVersion, grant.PostId);
    }
}
