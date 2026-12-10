using Infrastucture.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastucture.Data
{
    public sealed class DbContextProvider<TContext> : IDbContextProvider<TContext>
        where TContext : DbContext, IDisposable
    {
        private readonly TContext _dbContext;

        public DbContextProvider(TContext dbContext) => _dbContext = dbContext;

        public TContext GetDbContext() => _dbContext;

        public Task<TContext> GetDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_dbContext);
    }
}
