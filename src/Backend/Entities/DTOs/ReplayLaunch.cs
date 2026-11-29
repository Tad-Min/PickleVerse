using System.ComponentModel.DataAnnotations;
using PickleVerse.Replays;

namespace Entities.DTOs;

/// <summary>Contains the match, one-time launch URL, and expiry for administrator replay playback.</summary>
public sealed record ReplayLaunchLink(Guid MatchId, string Url, DateTime ExpiresAt);
/// <summary>Binds a replay grant to an administrator, authentication version, match, and expiry.</summary>
public sealed record ReplayLaunchAccess(Guid AdminId, int AuthVersion, Guid MatchId, DateTime ExpiresAt);
/// <summary>Contains the replay metadata and temporary grant used by the viewer to request chunks.</summary>
public sealed record ReplayLaunchView(Guid MatchId, string Grant, DateTime ExpiresAt, ReplayMetadata Metadata);
public sealed class ReplayLaunchRedeem
{
    [Required, RegularExpression("^[a-f0-9]{64}$")]
    public string Code { get; set; } = "";
}
