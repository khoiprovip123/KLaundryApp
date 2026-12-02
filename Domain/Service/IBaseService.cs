// Interface giữ ở Domain (thuần, không EF/HttpContext/IQueryable).
// Không còn SearchQuery — read side dùng I*ReadService (Application), controller dùng MediatR.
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

    }
}
