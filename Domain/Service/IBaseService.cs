// Interface giữ ở Domain (thuần, không EF/HttpContext).
// Các member lộ EF/IQueryable-ko-cần (ListAsync, GetList, SqlQuery, GetEntry,
// ExcuteSqlCommandAsync) đã được xoá — không còn caller ngoài Infrastructure.
// SearchQuery giữ lại vì LaundryAPI/Controllers/IRSequencesController đang dùng.
using Domain.Entity;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace Domain.Service
{
    public interface IBaseService<T> where T : BaseEntity
    {

        T GetById(object id);
        Task<T> GetByIdAsync(object id);

        T Create(T entity);
        Task<T> CreateAsync(T entity);
        Task<IEnumerable<T>> CreateAsync(IEnumerable<T> entities);

        /// <summary>
        /// Update entity
        /// </summary>
        /// <param name="entity">Entity</param>
        void Update(T entity);
        Task UpdateAsync(T entity);
        Task UpdateAsync(IEnumerable<T> entities);

        /// <summary>
        /// Delete entity
        /// </summary>
        /// <param name="entity">Entity</param>
        void Delete(T entity);
        Task DeleteAsync(T entity);
        Task DeleteAsync(IEnumerable<T> entities);

        public IQueryable<T> SearchQuery(Expression<Func<T, bool>> domain = null, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null, int offSet = 0, int limit = 0,
            bool isPagingEnabled = false);

    }
}
