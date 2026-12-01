using Entities.DTOs;

namespace Services.Interfaces;

// Hợp đồng truy cập trạng thái social tạm thời trên Redis: presence cho hub và grant playback.
public interface ISocialSessionService
{
    /// <summary>Refresh the player's presence for one SignalR connection.</summary>
    Task Touch(Guid player, string connectionId);
    /// <summary>Remove one disconnected SignalR connection from the player's presence.</summary>
    Task Leave(Guid player, string connectionId);
    /// <summary>List the player's active social connection identifiers.</summary>
    Task<string[]> Connections(Guid player);
    /// <summary>Store a temporary video grant for the specific player, authentication version, and post.</summary>
    Task GrantVideo(string token, SocialVideoAccess access);
    /// <summary>Read the playback grant associated with the supplied video token.</summary>
    Task<SocialVideoAccess?> ReadVideoGrant(string token);
}
