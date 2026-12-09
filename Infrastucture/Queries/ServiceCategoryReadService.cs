using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.ServiceCategories.Abstractions;
using Application.ServiceCategories.Queries;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class ServiceCategoryReadService : IServiceCategoryReadService
    {
        private readonly LaundryDbContext _dbContext;

        public ServiceCategoryReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<ServiceCategoryDto>> GetCategoriesAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken)
        {
            // Company scoping do global query filter của DbContext áp dụng.
            var categories = _dbContext.Set<ServiceCategory>().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();
                categories = categories.Where(c => c.Name.ToLower().Contains(kw));
            }

            var totalItems = await categories.CountAsync(cancellationToken);

            var items = await categories
                .OrderByDescending(c => c.DateCreated)
                .Skip(offset)
                .Take(limit)
                .Select(c => new ServiceCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Active = c.Active,
                    ServiceCount = _dbContext.Set<Service>().Count(s => s.CategoryId == c.Id)
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<ServiceCategoryDto>(totalItems, offset, limit)
            {
                Items = items,
            };
        }

        public async Task<bool> IsInUseAsync(Guid categoryId, CancellationToken cancellationToken)
        {
            return await _dbContext.Set<Service>()
                .AnyAsync(s => s.CategoryId == categoryId, cancellationToken);
        }
    }
}
