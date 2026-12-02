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
            Guid companyId,
            int limit,
            int offset,
            CancellationToken cancellationToken)
        {
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 10;

            var query = _dbContext.PermissionGroups
                .AsNoTracking()
                .Where(g => g.CompanyId == companyId);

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
            Guid companyId,
            Guid permissionGroupId,
            bool includeEmployees,
            CancellationToken cancellationToken)
        {
            var dto = await _dbContext.PermissionGroups
                .AsNoTracking()
                .Where(g => g.Id == permissionGroupId && g.CompanyId == companyId)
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

            if (includeEmployees)
                dto.Employees = await FetchEmployeesAsync(companyId, permissionGroupId, cancellationToken);

            return dto;
        }

        public async Task<List<EmployeeDto>?> GetEmployeesByPermissionGroupAsync(
            Guid companyId,
            Guid permissionGroupId,
            CancellationToken cancellationToken)
        {
            // Xác thực nhóm quyền thuộc company trước khi trả danh sách nhân viên.
            // Không tồn tại / khác company → null để handler báo "Không tìm thấy nhóm quyền".
            var exists = await _dbContext.PermissionGroups
                .AsNoTracking()
                .AnyAsync(g => g.Id == permissionGroupId && g.CompanyId == companyId, cancellationToken);

            if (!exists)
                return null;

            return await FetchEmployeesAsync(companyId, permissionGroupId, cancellationToken);
        }

        private async Task<List<EmployeeDto>> FetchEmployeesAsync(
            Guid companyId,
            Guid permissionGroupId,
            CancellationToken cancellationToken)
        {
            // 1 truy vấn: employees của nhóm + roles bằng subquery (tránh N+1).
            return await _dbContext.EmployeePermissionGroups
                .AsNoTracking()
                .Where(epg => epg.PermissionGroupId == permissionGroupId
                              && epg.PermissionGroup.CompanyId == companyId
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
