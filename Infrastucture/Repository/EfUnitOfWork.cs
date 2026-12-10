using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastucture.Repository
{
    public class EfUnitOfWork : IUnitOfWork
    {
        private readonly IDbContextProvider<LaundryDbContext> _dbContextProvider;
        private IDbContextTransaction? _transaction;
        private bool _begun;

        public EfUnitOfWork(IDbContextProvider<LaundryDbContext> dbContextProvider)
        {
            _dbContextProvider = dbContextProvider;
        }

        public async Task BeginTransactionAsync()
        {
            if (_transaction != null) return;

            var db = await _dbContextProvider.GetDbContextAsync();
            _transaction = await db.Database.BeginTransactionAsync();
            _begun = true;
        }

        public async Task CommitAsync()
        {
            // Commit khi chưa từng Begin = lost write im lặng — fail loud.
            if (!_begun)
                throw new InvalidOperationException("CommitAsync phải được gọi sau BeginTransactionAsync.");

            if (_transaction == null) return; // đã commit trước đó — idempotent

            var db = await _dbContextProvider.GetDbContextAsync();
            try
            {
                await db.SaveChangesAsync();
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
            catch
            {
                await RollbackAsync();
                throw;
            }
        }

        public async Task RollbackAsync()
        {
            if (_transaction == null) return;

            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }
}
