// Repository interface duy nhất (đã consolidate IRepository + IAsyncRepository).
// Các member lộ EF/Infrastructure (Table, SqlQuery, GetEntry, SearchQuery(ISpecification),
// ListAsync(spec), FirstOrDefaultAsync(spec), CountAsync(spec), Bulk*, Ensure*,
// ExcuteSqlCommandAsync, DbContext) đã được xoá — không còn caller ngoài Infrastructure.
// IQueryable ở đây là System.Linq, không kéo tham chiếu EF vào Domain.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace Domain.Interfaces
{
    public interface IAsyncRepository<T> where T : class
    {
        /// <summary>
        /// Get entity by identifier
        /// </summary>
        T GetById(params object[] keyValues);

        Task<T> GetByIdAsync(object id);

        /// <summary>
        /// Insert entity
        /// </summary>
        T Insert(T entity);

        void Update(T entity);

        void Delete(T entity);

        Task<T> InsertAsync(T entity);

        Task<IEnumerable<T>> InsertAsync(IEnumerable<T> entities, bool autoSave = true);

        Task UpdateAsync(T entity);

        Task UpdateAsync(IEnumerable<T> entities, bool autoSave = true);

        Task DeleteAsync(T entity);

        Task DeleteAsync(IEnumerable<T> entities, bool autoSave = true);

        Task<List<T>> SearchAsync(Expression<Func<T, bool>> domain = null, int offSet = 0, int limit = int.MaxValue);

        IQueryable<T> SearchQuery(Expression<Func<T, bool>> domain = null, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null, int offSet = 0, int limit = 0,
            bool isPagingEnabled = false);
    }
}
