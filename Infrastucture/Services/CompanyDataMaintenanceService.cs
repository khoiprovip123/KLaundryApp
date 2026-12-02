using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Companies.Abstractions;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Services
{
    public class CompanyDataMaintenanceService : ICompanyDataMaintenanceService
    {
        private readonly LaundryDbContext _dbContext;

        public CompanyDataMaintenanceService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task DeleteCompanyDataAsync(Guid targetCompanyId, CancellationToken cancellationToken)
        {
            // Cross-tenant maintenance: SuperAdmin không có company context nên bỏ global filter,
            // nhưng mọi query đều giới hạn tường minh theo targetCompanyId.
            // Giữ nguyên thứ tự xoá và tập entity như handler cũ.

            // 1. Payments trước (có FK đến Orders)
            var payments = await _dbContext.Payments
                .IgnoreQueryFilters()
                .Where(p => p.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (payments.Any())
            {
                _dbContext.Payments.RemoveRange(payments);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 2. Orders và OrderItems (OrderItems xoá cascade)
            var orders = await _dbContext.Orders
                .IgnoreQueryFilters()
                .Where(o => o.CompanyId == targetCompanyId)
                .Include(o => o.OrderItems)
                .ToListAsync(cancellationToken);
            if (orders.Any())
            {
                _dbContext.Orders.RemoveRange(orders);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 3. Partners
            var partners = await _dbContext.Partners
                .IgnoreQueryFilters()
                .Where(p => p.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (partners.Any())
            {
                _dbContext.Partners.RemoveRange(partners);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 4. Services
            var services = await _dbContext.Set<Service>()
                .IgnoreQueryFilters()
                .Where(s => s.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (services.Any())
            {
                _dbContext.Set<Service>().RemoveRange(services);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 5. PrintTemplates
            var printTemplates = await _dbContext.PrintTemplates
                .IgnoreQueryFilters()
                .Where(t => t.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (printTemplates.Any())
            {
                _dbContext.PrintTemplates.RemoveRange(printTemplates);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 6. IRSequences
            var irSequences = await _dbContext.IRSequences
                .IgnoreQueryFilters()
                .Where(s => s.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (irSequences.Any())
            {
                _dbContext.IRSequences.RemoveRange(irSequences);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // 7. EmployeePermissionGroups (liên kết với PermissionGroups của company)
            var permissionGroupIds = await _dbContext.PermissionGroups
                .IgnoreQueryFilters()
                .Where(pg => pg.CompanyId == targetCompanyId)
                .Select(pg => pg.Id)
                .ToListAsync(cancellationToken);

            if (permissionGroupIds.Any())
            {
                var employeePermissionGroups = await _dbContext.EmployeePermissionGroups
                    .IgnoreQueryFilters()
                    .Where(epg => permissionGroupIds.Contains(epg.PermissionGroupId))
                    .ToListAsync(cancellationToken);

                if (employeePermissionGroups.Any())
                {
                    // Không save tại đây: giữ nguyên cơ chế cũ (autoSave:false),
                    // lưu cùng với PermissionGroups ở bước 8.
                    _dbContext.EmployeePermissionGroups.RemoveRange(employeePermissionGroups);
                }
            }

            // 8. PermissionGroups
            var permissionGroups = await _dbContext.PermissionGroups
                .IgnoreQueryFilters()
                .Where(pg => pg.CompanyId == targetCompanyId)
                .ToListAsync(cancellationToken);
            if (permissionGroups.Any())
            {
                _dbContext.PermissionGroups.RemoveRange(permissionGroups);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
