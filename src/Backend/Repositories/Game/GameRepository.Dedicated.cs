using Microsoft.EntityFrameworkCore;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>Read active online matches for Dedicated reconciliation.</summary>
    public Task<List<Entities.Models.Gamematch>> ActiveOnlineMatches() => MatchQueries.Query(db)
        .Where(m => m.Kind != "BotPractice" && (m.Status == MatchStatus.Playing || m.Status == MatchStatus.Preparing))
        .OrderBy(m => m.Createdat).ToListAsync();
    /// <summary>Check whether the match uses Dedicated authority.</summary>
    public Task<bool> IsDedicated(Guid match) => db.Gamematches.AsNoTracking().AnyAsync(m => m.Matchid == match && m.Authoritymode == MatchAuthorityMode.Dedicated);
    /// <summary>Check whether the player is eligible to enter the Dedicated roster.</summary>
    public Task<bool> CanAdmitDedicated(Guid match, Guid player) => db.Gamematches.AsNoTracking().AnyAsync(m =>
        m.Matchid == match && m.Authoritymode == MatchAuthorityMode.Dedicated && m.Status == MatchStatus.Playing
        && m.Gamematchplayers.Any(p => p.Playerid == player) && db.Users.Any(u => u.Userid == player && u.Status == UserStatus.Active)
        && !db.DedicatedOperations.Any(o => o.MatchId == match));
    /// <summary>Update the match's last Dedicated heartbeat timestamp.</summary>
    public Task TouchDedicated(Guid match) => db.Gamematches.Where(m => m.Matchid == match && m.Authoritymode == MatchAuthorityMode.Dedicated && m.Status == MatchStatus.Playing)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.Serverheartbeatat, DateTime.UtcNow));
    /// <summary>Find playing Dedicated matches whose heartbeat has expired.</summary>
    public Task<List<Guid>> ExpiredDedicated(DateTime cutoff) => db.Gamematches.Where(m => m.Authoritymode == MatchAuthorityMode.Dedicated && m.Status == MatchStatus.Playing && (m.Serverheartbeatat ?? m.Updatedat) < cutoff)
        .OrderBy(m => m.Serverheartbeatat ?? m.Updatedat).Select(m => m.Matchid).Take(500).ToListAsync();
    /// <summary>Find Dedicated preparations that exceeded the allowed waiting period.</summary>
    public Task<List<Guid>> ExpiredDedicatedPreparations(DateTime cutoff) => db.Gamematches
        .Where(m => m.Authoritymode == MatchAuthorityMode.Dedicated && m.Status == MatchStatus.Preparing && m.Updatedat < cutoff)
        .OrderBy(m => m.Updatedat).Select(m => m.Matchid).Take(500).ToListAsync();
}
