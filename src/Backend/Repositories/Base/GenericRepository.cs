using Microsoft.EntityFrameworkCore;
using Repositories.Context;

namespace Repositories.Base
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected PickleVerseContext _context;

        /// <summary>Initializes the common persistence operations for an EF Core entity type.</summary>
        public GenericRepository()
        {
            _context ??= new PickleVerseContext();
        }

        /// <summary>Initializes the common persistence operations for an EF Core entity type.</summary>
        public GenericRepository(PickleVerseContext context)
        {
            _context = context;
        }

        /// <summary>Read every entity of the repository's configured type.</summary>
        public List<T> GetAll()
        {
            return _context.Set<T>().ToList();
        }

        /// <summary>Read every entity of the repository's configured type.</summary>
        public async Task<List<T>> GetAllAsync()
        {
            return await _context.Set<T>().ToListAsync();
        }

        /// <summary>Add the entity and save the tracked context changes.</summary>
        public void Create(T entity)
        {
            _context.Add(entity);
            _context.SaveChanges();
        }

        /// <summary>Add the entity, save the tracked changes asynchronously, and return the affected entry count.</summary>
        public async Task<int> CreateAsync(T entity)
        {
            _context.Add(entity);
            return await _context.SaveChangesAsync();
        }

        /// <summary>Attach the supplied entity as modified and save its changes.</summary>
        public void Update(T entity)
        {
            _context.ChangeTracker.Clear();
            var tracker = _context.Attach(entity);
            tracker.State = EntityState.Modified;
            _context.SaveChanges();
        }

        /// <summary>Attach the supplied entity as modified and return the affected entry count after saving.</summary>
        public async Task<int> UpdateAsync(T entity)
        {
            _context.ChangeTracker.Clear();
            var tracker = _context.Attach(entity);
            tracker.State = EntityState.Modified;
            return await _context.SaveChangesAsync();
        }

        /// <summary>Delete the entity and return true after the context saves successfully.</summary>
        public bool Remove(T entity)
        {
            _context.Remove(entity);
            _context.SaveChanges();
            return true;
        }

        /// <summary>Delete the entity asynchronously and return true after the context saves successfully.</summary>
        public async Task<bool> RemoveAsync(T entity)
        {
            _context.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>Find an entity by its primary key.</summary>
        public T? GetById(int id)
        {
            return _context.Set<T>().Find(id);
        }

        /// <summary>Find an entity by its primary key.</summary>
        public async Task<T?> GetByIdAsync(int id)
        {
            return await _context.Set<T>().FindAsync(id);
        }

        /// <summary>Find an entity by its primary key.</summary>
        public T? GetById(string code)
        {
            return _context.Set<T>().Find(code);
        }

        /// <summary>Find an entity by its primary key.</summary>
        public async Task<T?> GetByIdAsync(string code)
        {
            return await _context.Set<T>().FindAsync(code);
        }

        /// <summary>Find an entity by its primary key.</summary>
        public T? GetById(Guid code)
        {
            return _context.Set<T>().Find(code);
        }

        /// <summary>Find an entity by its primary key.</summary>
        public async Task<T?> GetByIdAsync(Guid code)
        {
            return await _context.Set<T>().FindAsync(code);
        }

        /// <summary>Track a new entity for the next EF Core save.</summary>
        public void PrepareCreate(T entity)
        {
            _context.Add(entity);
        }

        /// <summary>Track an entity update for the next EF Core save.</summary>
        public void PrepareUpdate(T entity)
        {
            var tracker = _context.Attach(entity);
            tracker.State = EntityState.Modified;
        }

        /// <summary>Track an entity deletion for the next EF Core save.</summary>
        public void PrepareRemove(T entity)
        {
            _context.Remove(entity);
        }

        /// <summary>Persist the context's tracked changes and return the affected entry count.</summary>
        public int Save()
        {
            return _context.SaveChanges();
        }

        /// <summary>Persist the context's tracked changes asynchronously and return the affected entry count.</summary>
        public async Task<int> SaveAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
