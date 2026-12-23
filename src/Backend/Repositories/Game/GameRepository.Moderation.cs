using Entities.DTOs;
using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>Read account sanctions newest first, optionally filtered by player.</summary>
    public Task<List<UserSanction>> Sanctions(Guid? user = null) => SanctionHistory(user).ToListAsync();

    /// <summary>Read the administration history with player names and the deciding administrator's name or email.</summary>
    public Task<List<AdminSanctionDto>> AdminSanctions(Guid? user) => SanctionHistory(user)
        .Select(x => new AdminSanctionDto(x.SanctionId, x.UserId,
            db.Playerprofiles.Where(p => p.Userid == x.UserId).Select(p => p.Playername).FirstOrDefault(),
            x.ActorId,
            db.Set<AdminProfile>().Where(p => p.UserId == x.ActorId && !string.IsNullOrWhiteSpace(p.FullName))
                .Select(p => p.FullName).FirstOrDefault()
                ?? db.Users.Where(u => u.Userid == x.ActorId).Select(u => u.Email).FirstOrDefault(),
            x.Restriction, x.Reason, x.CreatedAt, x.ExpiresAt, x.RevokedAt,
            x.RevokedBy, x.RevocationReason, x.ReportMatchId, x.ReporterId)).ToListAsync();

    IQueryable<UserSanction> SanctionHistory(Guid? user) => db.UserSanctions.AsNoTracking()
        .Where(x => user == null || x.UserId == user).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.SanctionId);

    /// <summary>Find an individual account sanction by its identifier.</summary>
    public Task<UserSanction?> Sanction(Guid id) => db.UserSanctions.SingleOrDefaultAsync(x => x.SanctionId == id);
    /// <summary>Track a newly issued account sanction.</summary>
    public void AddSanction(UserSanction value) => db.UserSanctions.Add(value);
    /// <summary>Read sanction appeals newest first, optionally filtered by player.</summary>
    public Task<List<SanctionAppeal>> Appeals(Guid? user = null) => AppealHistory(user).ToListAsync();

    /// <summary>Read appeals with player names and the reviewing administrator's name or email.</summary>
    public Task<List<AdminAppealDto>> AdminAppeals(Guid? user) => AppealHistory(user)
        .Select(x => new AdminAppealDto(x.AppealId, x.SanctionId, x.UserId,
            db.Playerprofiles.Where(p => p.Userid == x.UserId).Select(p => p.Playername).FirstOrDefault(),
            x.Statement, x.Status, x.CreatedAt, x.UpdatedAt, x.ReviewerId,
            db.Set<AdminProfile>().Where(p => p.UserId == x.ReviewerId && !string.IsNullOrWhiteSpace(p.FullName))
                .Select(p => p.FullName).FirstOrDefault()
                ?? db.Users.Where(u => u.Userid == x.ReviewerId).Select(u => u.Email).FirstOrDefault(),
            x.DecisionReason)).ToListAsync();

    IQueryable<SanctionAppeal> AppealHistory(Guid? user) => db.SanctionAppeals.AsNoTracking()
        .Where(x => user == null || x.UserId == user).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.AppealId);

    /// <summary>Find the tracked appeal record by its ID.</summary>
    public Task<SanctionAppeal?> Appeal(Guid id) => db.SanctionAppeals.SingleOrDefaultAsync(x => x.AppealId == id);
    /// <summary>Find the appeal already filed against the supplied sanction.</summary>
    public Task<SanctionAppeal?> AppealForSanction(Guid id) => db.SanctionAppeals.SingleOrDefaultAsync(x => x.SanctionId == id);
    /// <summary>Track a new appeal for persistence.</summary>
    public void AddAppeal(SanctionAppeal value) => db.SanctionAppeals.Add(value);
    /// <summary>Read live matches that satisfy the requested moderation criteria.</summary>
    public Task<List<Guid>> ActiveMatches(Guid user) => db.Gamematches.AsNoTracking()
        .Where(m => (m.Status == MatchStatus.Playing || m.Status == MatchStatus.Preparing) && m.Gamematchplayers.Any(p => p.Playerid == user))
        .OrderBy(m => m.Matchid).Select(m => m.Matchid).ToListAsync();
    /// <summary>Lock the player report while applying a moderation decision.</summary>
    public Task<Reportplayerinmatch?> LockReport(Guid reporter, Guid reported, Guid match) => db.Reportplayerinmatches
        .FromSqlInterpolated($"SELECT * FROM reportplayerinmatch WHERE reporterid={reporter} AND reportedplayerid={reported} AND matchid={match} FOR UPDATE")
        .SingleOrDefaultAsync();
    /// <summary>Store the administrator's pending request to stop a match.</summary>
    public async Task<DedicatedOperationRecord> RequestStop(Guid match, Guid actor, string reason, DateTime now)
    {
        var existing = await db.DedicatedOperations.SingleOrDefaultAsync(x => x.MatchId == match);
        if (existing != null) return existing;
        var op = new DedicatedOperationRecord { OperationId = Guid.NewGuid(), MatchId = match, ActorId = actor, Reason = reason, CreatedAt = now };
        db.DedicatedOperations.Add(op); return op;
    }
    // Caller holds the account row lock. Expiry never erases the original decision.
    /// <summary>Find the restriction that currently applies to the account.</summary>
    public async Task<UserStatus> EffectiveRestriction(Guid user, DateTime now)
    {
        var active = await db.UserSanctions.Where(x => x.UserId == user && x.RevokedAt == null && (x.ExpiresAt == null || x.ExpiresAt > now))
            .Select(x => x.Restriction).ToListAsync();
        return active.Contains(UserStatus.Banned) ? UserStatus.Banned : active.Contains(UserStatus.Suspended) ? UserStatus.Suspended : UserStatus.Active;
    }
    /// <summary>Check whether an account has recorded sanctions.</summary>
    public Task<bool> HasSanctionHistory(Guid user) => db.UserSanctions.AnyAsync(x => x.UserId == user);
    /// <summary>Find accounts whose restrictions have expired and require reconciliation.</summary>
    public Task<List<Guid>> ExpiredRestrictionUsers(DateTime now) => db.Users.Where(u => u.Status != UserStatus.Active
        && db.UserSanctions.Any(x => x.UserId == u.Userid) && !db.UserSanctions.Any(x => x.UserId == u.Userid && x.RevokedAt == null
            && (x.ExpiresAt == null || x.ExpiresAt > now))).Select(u => u.Userid).Take(100).ToListAsync();
    /// <summary>Associate an administrative operation with the active Dedicated lease.</summary>
    public Task BindOperation(Guid operation, string lease) => db.DedicatedOperations.Where(x => x.OperationId == operation && x.LeaseId == "")
        .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseId, lease));
    /// <summary>Read the queued stop operations still awaiting processing.</summary>
    public Task<List<Guid>> PendingStops() => db.DedicatedOperations.Where(x => db.Gamematches.Any(m => m.Matchid == x.MatchId
        && (m.Status == MatchStatus.Playing || m.Status == MatchStatus.Preparing))).Select(x => x.MatchId).Take(10).ToListAsync();
}
