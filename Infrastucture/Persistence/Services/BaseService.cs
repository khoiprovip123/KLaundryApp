// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class BaseService<TEntity> : IBaseService<TEntity> where TEntity : BaseEntity
    {
        private readonly IAsyncRepository<TEntity> _repository;
        protected readonly IWorkContext _workContext;
        protected readonly IDbContextProvider<LaundryDbContext> _dbContextProvider;

        public BaseService(IAsyncRepository<TEntity> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider)
        {
            _repository = repository;
            _workContext = workContext;
            _dbContextProvider = dbContextProvider;
        }

        protected System.Threading.Tasks.Task<int> SaveChangesAsync()
            => _dbContextProvider.GetDbContext().SaveChangesAsync();

        protected string UserId => _workContext.IsAuthenticated ? _workContext.UserId : null;


        public TEntity Create(TEntity entity)
        {
            entity.CreatedById = UserId;
            entity.UpdateById = UserId;
            _repository.Insert(entity);
            return entity;
        }

        public virtual async Task<TEntity> CreateAsync(TEntity entity)
        {
            entity.CreatedById = UserId;
            entity.UpdateById = UserId;
            await CreateAsync(new List<TEntity>() { entity });
            return entity;
        }

        public virtual async Task<IEnumerable<TEntity>> CreateAsync(IEnumerable<TEntity> entities)
        {
            if (!entities.Any())
                return entities;

            if (!string.IsNullOrEmpty(UserId))
            {
                foreach (var entity in entities)
                {
                    entity.CreatedById = UserId;
                    entity.UpdateById = UserId;
                }
            }

            await _repository.InsertAsync(entities, autoSave: false);

            await SaveChangesAsync();

            return entities;
        }

        public void Delete(TEntity entity)
        {
            _repository.Delete(entity);
        }

        public virtual async Task DeleteAsync(TEntity entity)
        {
            await DeleteAsync(new List<TEntity>() { entity });
        }

        public virtual async Task DeleteAsync(IEnumerable<TEntity> entities)
        {
            await _repository.DeleteAsync(entities, false);
            await SaveChangesAsync();
        }

        public TEntity GetById(object id)
        {
            return _repository.GetById(id);
        }

        public virtual async Task<TEntity> GetByIdAsync(object id)
        {
            if (id is string)
                id = Guid.Parse(id.ToString());
            return await _repository.GetByIdAsync(id);
        }

        /// <summary>
        /// Query tracked có filter — chỉ dùng nội bộ các service persistence (write side).
        /// Không expose qua IBaseService để Application/API không chạm IQueryable.
        /// </summary>
        protected IQueryable<TEntity> SearchQuery(Expression<Func<TEntity, bool>> domain = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null, int offSet = 0, int limit = 0,
        bool isPagingEnabled = false)
        {
            return _repository.SearchQuery(domain: domain, orderBy: orderBy, offSet: offSet, limit: limit, isPagingEnabled: isPagingEnabled);
        }

        public void Update(TEntity entity)
        {
            _repository.Update(entity);
        }

        public virtual async Task UpdateAsync(TEntity entity)
        {
            await UpdateAsync(new List<TEntity>() { entity });
        }

        public virtual async Task UpdateAsync(IEnumerable<TEntity> entities)
        {
            if (!entities.Any())
                return;

            if (!string.IsNullOrEmpty(UserId))
            {
                foreach (var entity in entities)
                {
                    entity.UpdateById = UserId;
                    entity.LastUpdated = DateTime.UtcNow;
                }
            }

            await _repository.UpdateAsync(entities, autoSave: false);


            await SaveChangesAsync();

        }
    }
}
