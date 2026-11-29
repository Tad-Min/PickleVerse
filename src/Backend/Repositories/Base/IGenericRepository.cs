using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Repositories.Base
{
    public interface IGenericRepository<T> where T : class
    {
        /// <summary>Read every entity of the repository's configured type.</summary>
        List<T> GetAll();
        /// <summary>Read every entity of the repository's configured type.</summary>
        Task<List<T>> GetAllAsync();
        /// <summary>Add the entity and save the tracked context changes.</summary>
        void Create(T entity);
        /// <summary>Add the entity, save the tracked changes asynchronously, and return the affected entry count.</summary>
        Task<int> CreateAsync(T entity);
        /// <summary>Attach the supplied entity as modified and save its changes.</summary>
        void Update(T entity);
        /// <summary>Attach the supplied entity as modified and return the affected entry count after saving.</summary>
        Task<int> UpdateAsync(T entity);
        /// <summary>Delete the entity and return true after the context saves successfully.</summary>
        bool Remove(T entity);
        /// <summary>Delete the entity asynchronously and return true after the context saves successfully.</summary>
        Task<bool> RemoveAsync(T entity);
        /// <summary>Find an entity by its primary key.</summary>
        T? GetById(int id);
        /// <summary>Find an entity by its primary key.</summary>
        Task<T?> GetByIdAsync(int id);
        /// <summary>Find an entity by its primary key.</summary>
        T? GetById(string code);
        /// <summary>Find an entity by its primary key.</summary>
        Task<T?> GetByIdAsync(string code);
        /// <summary>Find an entity by its primary key.</summary>
        T? GetById(Guid code);
        /// <summary>Find an entity by its primary key.</summary>
        Task<T?> GetByIdAsync(Guid code);
        /// <summary>Track a new entity for the next EF Core save.</summary>
        void PrepareCreate(T entity);
        /// <summary>Track an entity update for the next EF Core save.</summary>
        void PrepareUpdate(T entity);
        /// <summary>Track an entity deletion for the next EF Core save.</summary>
        void PrepareRemove(T entity);
        /// <summary>Persist the context's tracked changes and return the affected entry count.</summary>
        int Save();
        /// <summary>Persist the context's tracked changes asynchronously and return the affected entry count.</summary>
        Task<int> SaveAsync();
    }
}
