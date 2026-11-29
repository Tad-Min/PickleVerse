using System.Data;
using Repositories.Game;

namespace Repositories.Interfaces;

public interface IAppActivityRepository
{
    /// <summary>Begin a transaction on the current context's PostgreSQL connection.</summary>
    Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolation = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default);
    /// <summary>Lock the player's PostgreSQL profile row and return its recorded cumulative activity time.</summary>
    Task<long?> LockActivityTotal(Guid player);
    /// <summary>Read activity records grouped by day for the player.</summary>
    Task<Dictionary<DateOnly, long>> ActivityDays(Guid player, DateOnly since);
    /// <summary>Set the player's recorded cumulative activity time in PostgreSQL.</summary>
    Task SetActivityTotal(Guid player, long total);
    /// <summary>Persist the activity attributed to the player for the specified reporting day.</summary>
    Task SaveActivityDay(Guid player, DateOnly day, long seconds);
}
