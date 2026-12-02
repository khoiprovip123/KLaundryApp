using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Companies.Abstractions;
using Application.Companies.Queries;
using Application.DTOs;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class CompanyReadService : ICompanyReadService
    {
        private readonly LaundryDbContext _dbContext;

        public CompanyReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<CompanyDto>> GetCompaniesAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken)
        {
            // Company là bảng registry global: không có global query filter, không lọc tenant.
            var companies = _dbContext.Companies.AsNoTracking();

            var totalItems = await companies.CountAsync(cancellationToken);

            var items = await companies
                .OrderByDescending(x => x.SubscriptionStartDate)
                .Skip(offset)
                .Take(limit)
                .Select(c => new CompanyDto
                {
                    Id = c.Id,
                    CompanyName = c.CompanyName,
                    OwnerName = c.OwnerName,
                    Phone = c.Phone,
                    SubscriptionStartDate = c.SubscriptionStartDate,
                    PeriodLockDate = c.PeriodLockDate,
                    Active = c.Active,
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<CompanyDto>(totalItems, offset, limit)
            {
                Items = items,
            };
        }

        public async Task<Company?> GetCompanyByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            return await _dbContext.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }
    }
}
