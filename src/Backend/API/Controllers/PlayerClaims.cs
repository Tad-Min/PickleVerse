using System.Security.Claims;

namespace API.Controllers;

internal static class PlayerClaims
{
    /// <summary>Read the authenticated player's UUID from the name identifier claim.</summary>
    internal static Guid GetPlayerId(this ClaimsPrincipal player) =>
        Guid.Parse(player.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Read the UUID from the name identifier claim, using Guid.Empty for missing or invalid values.</summary>
    internal static Guid GetPlayerIdOrEmpty(this ClaimsPrincipal player) =>
        Guid.TryParse(player.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : Guid.Empty;
}
