using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Repositories.Context;
using Repositories.Implementations;
using Repositories.Interfaces;
using Repositories.Game;

namespace Repositories.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly PickleVerseContext _context;
        private IDbContextTransaction? _transaction;

        private IUserRepository? _users;
        private IPlayerProfileRepository? _profiles;
        private IEconomyRepository? _economy;
        private ITrainingRepository? _training;
        private IAiCoachingRepository? _aiCoaching;
        private IMatchRepository? _matches;
        private IFriendRepository? _friends;
        private IMissionRepository? _missions;
        private IAchievementRepository? _achievements;
        private GameRepository? _game;

        /// <summary>Shares the supplied EF Core context and transaction scope across the player's repositories.</summary>
        public UnitOfWork(PickleVerseContext context)
        {
            _context = context;
        }

        public IUserRepository Users => _users ??= new UserRepository(_context);
        public IPlayerProfileRepository Profiles => _profiles ??= new PlayerProfileRepository(_context);
        public IEconomyRepository Economy => _economy ??= new EconomyRepository(_context);
        public ITrainingRepository Training => _training ??= new TrainingRepository(_context);
        public IAiCoachingRepository AiCoaching => _aiCoaching ??= new AiCoachingRepository(_context);
        public IMatchRepository Matches => _matches ??= new MatchRepository(_context);
        public IFriendRepository Friends => _friends ??= new FriendRepository(_context);
        public IMissionRepository Missions => _missions ??= new MissionRepository(_context);
        public IAchievementRepository Achievements => _achievements ??= new AchievementRepository(_context);
        public IAppActivityRepository Activity => Game;
        public GameRepository Game => _game ??= new GameRepository(_context);

        /// <summary>Persist tracked EF Core changes asynchronously and return the number of affected entries.</summary>
        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        /// <summary>Persist tracked EF Core changes and return the number of affected entries.</summary>
        public int SaveChanges()
        {
            return _context.SaveChanges();
        }

        /// <summary>Begin a transaction on the current context's PostgreSQL connection.</summary>
        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        /// <summary>Save tracked changes, commit the active transaction, and release its resources.</summary>
        public async Task CommitTransactionAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                if (_transaction != null)
                {
                    await _transaction.CommitAsync();
                }
            }
            finally
            {
                await DisposeTransactionAsync();
            }
        }

        /// <summary>Roll back the active transaction and release its resources.</summary>
        public async Task RollbackTransactionAsync()
        {
            try
            {
                if (_transaction != null)
                {
                    await _transaction.RollbackAsync();
                }
            }
            finally
            {
                await DisposeTransactionAsync();
            }
        }

        /// <summary>Release the active transaction and clear the unit of work's reference to it.</summary>
        private async Task DisposeTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        /// <summary>Dispose the active transaction, if any, and release the shared EF Core context.</summary>
        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}
