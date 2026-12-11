using System.Data;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PickleVerse.Progression;
using Repositories.Context;
using Repositories.Interfaces;

namespace Repositories.Game;

public interface IRepositoryTransaction : IAsyncDisposable
{
    /// <summary>Commit the current PostgreSQL transaction.</summary>
    Task CommitAsync(CancellationToken cancellationToken = default);
}

// All repositories in a request share the scoped context and its transaction.
/// <summary>Provides game queries and writes over the unit of work's shared PostgreSQL context.</summary>
public sealed partial class GameRepository(PickleVerseContext db) : IAppActivityRepository
{
    /// <summary>Wraps the EF Core transaction behind the repository transaction interface.</summary>
    sealed class Transaction(IDbContextTransaction transaction) : IRepositoryTransaction
    {
        /// <summary>Commit the current PostgreSQL transaction.</summary>
        public Task CommitAsync(CancellationToken cancellationToken = default) => transaction.CommitAsync(cancellationToken);
        /// <summary>Dispose the underlying EF Core transaction asynchronously.</summary>
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }

    /// <summary>Begin a transaction on the current context's PostgreSQL connection.</summary>
    public async Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default) => new Transaction(await db.Database.BeginTransactionAsync(isolation, cancellationToken));
    /// <summary>Persist tracked EF Core changes asynchronously and return the number of affected entries.</summary>
    public Task<int> SaveChangesAsync() => db.SaveChangesAsync();
    /// <summary>Clear EF Core's tracked entities so later reads can load fresh data.</summary>
    public void ClearTracking() => db.ChangeTracker.Clear();
    /// <summary>Acquire a PostgreSQL advisory lock for the supplied key until the current transaction ends.</summary>
    public Task Lock(string key) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key},0))");
    /// <summary>Probe required tables and columns for database schema compatibility.</summary>
    public async Task CheckSchema(CancellationToken cancellationToken)
    {
        await db.Users.Select(user => user.IsVerified).Take(1).ToListAsync(cancellationToken);
        await db.EmailChallenges.Select(challenge => challenge.Purpose).Take(1).ToListAsync(cancellationToken);
        await db.MembershipOrders.Select(order => order.OrderCode).Take(1).ToListAsync(cancellationToken);
        await db.Matchscores.OrderBy(score => score.Matchid).Select(score => score.Teamastartside).Take(1).ToListAsync(cancellationToken);
        await db.Set<SocialPost>().OrderBy(post => post.PostId).Select(post => post.PostId).Take(1).ToListAsync(cancellationToken);
        await db.Set<SocialMessage>().OrderBy(message => message.MessageId).Select(message => message.MessageId).Take(1).ToListAsync(cancellationToken);
    }

    /// <summary>Lock the player's profile row inside the current transaction and optionally track the result.</summary>
    public Task<Playerprofile?> LockProfile(Guid player, bool tracking = true)
    {
        var query = db.Playerprofiles.FromSqlInterpolated($"SELECT * FROM playerprofiles WHERE userid={player} FOR UPDATE");
        return (tracking ? query : query.AsNoTracking()).SingleOrDefaultAsync();
    }

    /// <summary>Read the creation timestamp of an existing account.</summary>
    public Task<DateTime> AccountCreated(Guid player) => db.Users.Where(u => u.Userid == player).Select(u => u.Createdat).SingleAsync();
    /// <summary>Read the account's current status, returning null when the account cannot be found.</summary>
    public Task<UserStatus?> AccountStatus(Guid player) => db.Users.Where(u => u.Userid == player).Select(u => (UserStatus?)u.Status).SingleOrDefaultAsync();
    /// <summary>Read the player's display name, returning null when no profile exists.</summary>
    public Task<string?> PlayerName(Guid player) => db.Playerprofiles.Where(p => p.Userid == player).Select(p => p.Playername).SingleOrDefaultAsync();
    /// <summary>Lock the player's PostgreSQL profile row and return its recorded cumulative activity time.</summary>
    public async Task<long?> LockActivityTotal(Guid player) => (await LockProfile(player, tracking: false))?.Timeplayedseconds;
    /// <summary>Set the player's recorded cumulative activity time in PostgreSQL.</summary>
    public Task SetActivityTotal(Guid player, long total) => db.Playerprofiles.Where(p => p.Userid == player)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Timeplayedseconds, total));
    /// <summary>Read the requested player profiles with their associated user records.</summary>
    public Task<List<Playerprofile>> Profiles(Guid[] ids) => db.Playerprofiles.AsNoTracking().Include(p => p.User)
        .Where(p => ids.Contains(p.Userid) && p.User.Role.Rolename == "Player").ToListAsync();
}
