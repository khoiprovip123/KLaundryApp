using Infrastucture.Data;
using Infrastucture.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Domain.Entity;
using Domain.Interfaces;
using System.Linq.Expressions;

namespace Infrastucture.Repository
{
    public class EfRepository<T> : IAsyncRepository<T> where T : class
    {
        // Entity thuộc company phải đi qua query thường (áp global filter) thay vì Find(),
        // để lookup theo Id cũng không trả dữ liệu của company khác.
        private static readonly bool IsCompanyOwned = typeof(ICompanyOwnedEntity).IsAssignableFrom(typeof(T));

        private readonly IDbContextProvider<LaundryDbContext> _provider;
        private LaundryDbContext Db => _provider.GetDbContext();

        public EfRepository(IDbContextProvider<LaundryDbContext> provider) => _provider = provider;

        public Task<T?> FindAsync(params object[] keys)
        {
            if (IsCompanyOwned && keys.Length == 1 && keys[0] is Guid id)
                return ByIdQuery(id).FirstOrDefaultAsync();

            return Db.Set<T>().FindAsync(keys).AsTask();
        }

        public async Task<T> GetByIdAsync(object id)
        {
            if (IsCompanyOwned && id is Guid guid)
                return (await ByIdQuery(guid).FirstOrDefaultAsync())!;

            var entity = await Db.Set<T>().FindAsync(id);
            return entity!;
        }

        // Truy vấn theo Id qua DbSet để global query filter (tenant) được áp dụng.
        private IQueryable<T> ByIdQuery(Guid id)
        {
            var parameter = Expression.Parameter(typeof(T), "e");
            var idProperty = Expression.Call(
                typeof(EF), nameof(EF.Property), new[] { typeof(Guid) },
                parameter, Expression.Constant(nameof(BaseEntity.Id)));
            var predicate = Expression.Lambda<Func<T, bool>>(
                Expression.Equal(idProperty, Expression.Constant(id)), parameter);

            return Db.Set<T>().Where(predicate);
        }

        public async Task<T> InsertAsync(T entity)
        {
            await InsertAsync(new List<T>() { entity });
            return entity;
        }

        public async Task<IEnumerable<T>> InsertAsync(IEnumerable<T> entities, bool autoSave = true)
        {
            await Db.Set<T>().AddRangeAsync(entities);
            if (autoSave) await Db.SaveChangesAsync();
            return entities;
        }

        public async Task UpdateAsync(T entity)
        {
            await UpdateAsync(new List<T>() { entity });
        }

        public async Task UpdateAsync(IEnumerable<T> entities, bool autoSave = true)
        {
            if (entities == null)
                return;

            foreach (var entity in entities)
            {
                Db.Entry(entity).State = EntityState.Modified;
            }
            if (autoSave) await Db.SaveChangesAsync();
        }

        public async Task DeleteAsync(T entity)
        {
            await DeleteAsync(new List<T>() { entity });
        }

        public async Task DeleteAsync(IEnumerable<T> entities, bool autoSave = true)
        {
            Db.Set<T>().RemoveRange(entities);
            if (autoSave) await Db.SaveChangesAsync();
        }

        public T GetById(params object[] keyValues)
        {
            if (IsCompanyOwned && keyValues.Length == 1 && keyValues[0] is Guid id)
                return ByIdQuery(id).FirstOrDefault()!;

            return Db.Set<T>().Find(keyValues)!;
        }

        public T Insert(T entity)
        {
            Db.Set<T>().Add(entity);
            Db.SaveChanges();
            return entity;
        }

        public void Update(T entity)
        {
            Db.Set<T>().Update(entity);
            Db.SaveChanges();
        }

        public void Delete(T entity)
        {
            Db.Set<T>().Remove(entity);
            Db.SaveChanges();
        }

        public IQueryable<T> SearchQuery(Expression<Func<T, bool>> domain = null, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null, int offSet = 0, int limit = 0, bool isPagingEnabled = false)
        {
            // TRACKED query: write-side handlers (vd. CancelPayment) dựa vào ChangeTracker
            // để lưu child mới thêm vào navigation. KHÔNG thêm AsNoTracking() ở đây —
            // rollback PaymentOrder sẽ bị Detached và mất âm thầm.
            IQueryable<T> query = Db.Set<T>().AsQueryable();

            if (domain != null)
                query = query.Where(domain);

            if (orderBy != null)
                query = orderBy(query);

            if (isPagingEnabled && limit > 0)
                query = query.Skip(offSet).Take(limit);

            return query;
        }

        public Task<List<T>> SearchAsync(Expression<Func<T, bool>> domain = null, int offSet = 0, int limit = int.MaxValue)
        {
            IQueryable<T> query = Db.Set<T>().AsNoTracking();

            if (domain != null)
                query = query.Where(domain);

            if (limit > 0 && offSet >= 0)
                query = query.Skip(offSet).Take(limit);

            return query.ToListAsync();
        }
    }
}
