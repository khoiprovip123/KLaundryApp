using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Services.Abstractions;
using Domain.Entity;
using Application.Services.Queries;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class ServiceReadService : IServiceReadService
    {
        private readonly LaundryDbContext _dbContext;

        public ServiceReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<ServiceDto>> GetServicesAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken)
        {
            // Company scoping do global query filter của DbContext áp dụng.
            var services = _dbContext.Set<Service>()
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();
                services = services.Where(s =>
                    (s.Name != null && s.Name.ToLower().Contains(kw)) ||
                    (s.DefaultCode != null && s.DefaultCode.ToLower().Contains(kw)) ||
                    (s.Description != null && s.Description.ToLower().Contains(kw)));
            }

            var totalItems = await services.CountAsync(cancellationToken);

            var items = await services
                .OrderByDescending(x => x.DateCreated)
                .Skip(offset)
                .Take(limit)
                .Select(s => new ServiceDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    UnitPrice = s.UnitPrice,
                    UnitOfMeasure = s.UnitOfMeasure,
                    IsWeightBased = s.IsWeightBased,
                    MinimumWeight = s.MinimumWeight,
                    MinimumPrice = s.MinimumPrice,
                    Description = s.Description,
                    DefaultCode = s.DefaultCode,
                    ImageName = s.ImageName,
                    CategoryId = s.CategoryId,
                    CategoryName = s.Category != null ? s.Category.Name : null,
                    IsPinned = s.IsPinned,
                    Active = s.Active,
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<ServiceDto>(totalItems, offset, limit)
            {
                Items = items,
            };
        }

        public async Task<ServiceDto?> GetServiceByIdAsync(
            Guid serviceId,
            CancellationToken cancellationToken)
        {
            // Trả null cho cả "không tồn tại" và "khác company" (global query filter) để không lộ tồn tại cross-tenant.
            return await _dbContext.Set<Service>()
                .AsNoTracking()
                .Where(s => s.Id == serviceId)
                .Select(s => new ServiceDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    UnitPrice = s.UnitPrice,
                    UnitOfMeasure = s.UnitOfMeasure,
                    IsWeightBased = s.IsWeightBased,
                    MinimumWeight = s.MinimumWeight,
                    MinimumPrice = s.MinimumPrice,
                    Description = s.Description,
                    DefaultCode = s.DefaultCode,
                    ImageName = s.ImageName,
                    CategoryId = s.CategoryId,
                    CategoryName = s.Category != null ? s.Category.Name : null,
                    IsPinned = s.IsPinned,
                    Active = s.Active,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
