using System;
using System.Threading.Tasks;
using Repositories.Interfaces;
using Repositories.Game;

namespace Repositories.UnitOfWork
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        IPlayerProfileRepository Profiles { get; }
        IEconomyRepository Economy { get; }
        ITrainingRepository Training { get; }
        IAiCoachingRepository AiCoaching { get; }
        IMatchRepository Matches { get; }
        IFriendRepository Friends { get; }
        IMissionRepository Missions { get; }
        IAchievementRepository Achievements { get; }
        IAppActivityRepository Activity { get; }
        GameRepository Game { get; }

        /// <summary>Persist tracked EF Core changes asynchronously and return the number of affected entries.</summary>
        Task<int> SaveChangesAsync();
        /// <summary>Persist tracked EF Core changes and return the number of affected entries.</summary>
        int SaveChanges();
        /// <summary>Begin a transaction on the current context's PostgreSQL connection.</summary>
        Task BeginTransactionAsync();
        /// <summary>Save tracked changes, commit the active transaction, and release its resources.</summary>
        Task CommitTransactionAsync();
        /// <summary>Roll back the active transaction and release its resources.</summary>
        Task RollbackTransactionAsync();
    }
}
