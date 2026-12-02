using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Employees.Abstractions;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class EmployeeReadService : IEmployeeReadService
    {
        private readonly LaundryDbContext _dbContext;

        public EmployeeReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<EmployeeDto>> GetEmployeesAsync(
            Guid companyId,
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken)
        {
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 10;

            var query = _dbContext.Users
                .AsNoTracking()
                .Where(u => u.CompanyId == companyId && !u.IsSuperAdmin && !u.IsUserRoot);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.UserName != null && u.UserName.ToLower().Contains(keyword)) ||
                    (u.Email != null && u.Email.ToLower().Contains(keyword)) ||
                    (u.PhoneNumber != null && u.PhoneNumber.ToLower().Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);

            // Roles lấy bằng subquery join UserRoles/Roles trong projection (tránh N+1).
            var items = await query
                .OrderByDescending(u => u.UserName)
                .Skip(safeOffset)
                .Take(safeLimit)
                .Select(u => new EmployeeDto
                {
                    Id = u.Id,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    PhoneNumber = u.PhoneNumber ?? string.Empty,
                    CompanyId = u.CompanyId,
                    CompanyName = u.Company != null ? u.Company.CompanyName : string.Empty,
                    IsUserRoot = u.IsUserRoot,
                    Active = u.Active,
                    Roles = _dbContext.Roles
                        .Where(r => _dbContext.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == r.Id))
                        .Select(r => r.Name ?? string.Empty)
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<EmployeeDto>(totalItems, safeOffset, safeLimit)
            {
                Items = items
            };
        }

        public async Task<EmployeeDto?> GetEmployeeByIdAsync(
            Guid companyId,
            string employeeId,
            CancellationToken cancellationToken)
        {
            // Trả null cho cả "không tồn tại" và "khác company" để không lộ tồn tại cross-tenant.
            return await _dbContext.Users
                .AsNoTracking()
                .Where(u => u.Id == employeeId && u.CompanyId == companyId)
                .Select(u => new EmployeeDto
                {
                    Id = u.Id,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    PhoneNumber = u.PhoneNumber ?? string.Empty,
                    CompanyId = u.CompanyId,
                    CompanyName = u.Company != null ? u.Company.CompanyName : string.Empty,
                    IsUserRoot = u.IsUserRoot,
                    Active = u.Active,
                    Roles = _dbContext.Roles
                        .Where(r => _dbContext.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == r.Id))
                        .Select(r => r.Name ?? string.Empty)
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
