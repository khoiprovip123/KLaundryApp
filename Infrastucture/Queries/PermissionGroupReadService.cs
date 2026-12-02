using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.PermissionGroups.Abstractions;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class PermissionGroupReadService : IPermissionGroupReadService
    {
        private readonly LaundryDbContext _dbContext;

        public PermissionGroupReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<PermissionGroupDto>> GetPermissionGroupsAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken)
        {
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 10;

            // Company scoping do global query filter của DbContext áp dụng.
            var query = _dbContext.PermissionGroups
                .AsNoTracking();

            var totalItems = await query.CountAsync(cancellationToken);

            // Projection thay Include; EmployeeCount lấy bằng subquery COUNT (tránh N+1).
            var items = await query
                .OrderByDescending(g => g.Name)
                .Skip(safeOffset)
                .Take(safeLimit)
                .Select(g => new PermissionGroupDto
                {
                    Id = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    CompanyId = g.CompanyId,
                    CompanyName = g.Company != null ? g.Company.CompanyName : string.Empty,
                    Permissions = g.Permissions.Items,
                    Active = g.Active,
                    EmployeeCount = g.EmployeePermissionGroups.Count()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<PermissionGroupDto>(totalItems, safeOffset, safeLimit)
            {
                Items = items
            };
        }

        public async Task<PermissionGroupDto?> GetPermissionGroupByIdAsync(
            Guid permissionGroupId,
            bool includeEmployees,
            CancellationToken cancellationToken)
        {
            var dto = await _dbContext.PermissionGroups
                .AsNoTracking()
                .Where(g => g.Id == permissionGroupId)
                .Select(g => new PermissionGroupDto
                {
                    Id = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    CompanyId = g.CompanyId,
                    CompanyName = g.Company != null ? g.Company.CompanyName : string.Empty,
                    Permissions = g.Permissions.Items,
                    Active = g.Active,
                    EmployeeCount = g.EmployeePermissionGroups.Count()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (dto == null)
                return null;

            // Nhóm đã qua global query filter nên CompanyId luôn là company hiện tại;
            // dùng lại để scope ApplicationUser (không có global filter).
            if (includeEmployees && dto.CompanyId.HasValue)
                dto.Employees = await FetchEmployeesAsync(dto.CompanyId.Value, permissionGroupId, cancellationToken);

            return dto;
        }

        public async Task<List<EmployeeDto>?> GetEmployeesByPermissionGroupAsync(
            Guid permissionGroupId,
            CancellationToken cancellationToken)
        {
            // Global query filter đảm bảo chỉ thấy nhóm của company hiện tại.
            // Không tồn tại / khác company → null để handler báo "Không tìm thấy nhóm quyền".
            var companyId = await _dbContext.PermissionGroups
                .AsNoTracking()
                .Where(g => g.Id == permissionGroupId)
                .Select(g => (Guid?)g.CompanyId)
                .FirstOrDefaultAsync(cancellationToken);

            if (companyId == null)
                return null;

            return await FetchEmployeesAsync(companyId.Value, permissionGroupId, cancellationToken);
        }

        private async Task<List<EmployeeDto>> FetchEmployeesAsync(
            Guid companyId,
            Guid permissionGroupId,
            CancellationToken cancellationToken)
        {
            // EmployeePermissionGroup có global filter (qua PermissionGroup) + ApplicationUser không filter
            // nên vẫn kiểm tra employee thuộc đúng company. 1 truy vấn, roles bằng subquery (tránh N+1).
            return await _dbContext.EmployeePermissionGroups
                .AsNoTracking()
                .Where(epg => epg.PermissionGroupId == permissionGroupId
                              && epg.Employee != null
                              && epg.Employee.CompanyId == companyId)
                .Select(epg => new EmployeeDto
                {
                    Id = epg.Employee.Id,
                    UserName = epg.Employee.UserName ?? string.Empty,
                    Email = epg.Employee.Email ?? string.Empty,
                    PhoneNumber = epg.Employee.PhoneNumber ?? string.Empty,
                    CompanyId = epg.Employee.CompanyId,
                    CompanyName = epg.Employee.Company != null ? epg.Employee.Company.CompanyName : string.Empty,
                    IsUserRoot = epg.Employee.IsUserRoot,
                    Active = epg.Employee.Active,
                    Roles = _dbContext.Roles
                        .Where(r => _dbContext.UserRoles.Any(ur => ur.UserId == epg.Employee.Id && ur.RoleId == r.Id))
                        .Select(r => r.Name ?? string.Empty)
                        .ToList()
                })
                .ToListAsync(cancellationToken);
        }
    }
}
