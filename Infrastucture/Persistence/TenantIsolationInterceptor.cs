using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastucture.Persistence
{
    /// <summary>
    /// Write-side tenant isolation (global query filter chỉ bảo vệ đọc).
    /// - Có tenant scope: tự gán CompanyId khi Add; chặn sửa/xoá/đổi CompanyId chéo tenant.
    /// - Không tenant scope: fail-closed, từ chối MỌI ghi vào entity company-owned.
    /// DbContext không biết gì về authorization: cross-tenant hợp lệ phải mở
    /// <see cref="ITenantScope.Begin"/> sau khi đã authorize ở Application.
    /// Cũng là điểm gán audit (CreatedById/UpdateById/LastUpdated) duy nhất — mọi đường ghi
    /// (BaseService lẫn handler InsertAsync trực tiếp) đều đi qua SaveChanges.
    /// </summary>
    public sealed class TenantIsolationInterceptor : SaveChangesInterceptor
    {
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUser _currentUser;

        public TenantIsolationInterceptor(ITenantContext tenantContext, ICurrentUser currentUser)
        {
            _tenantContext = tenantContext ?? throw new ArgumentNullException(nameof(tenantContext));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            if (eventData.Context is not null)
            {
                StampAudit(eventData.Context);
                EnforceCompanyIsolation(eventData.Context);
            }

            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context is not null)
            {
                StampAudit(eventData.Context);
                EnforceCompanyIsolation(eventData.Context);
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void StampAudit(DbContext context)
        {
            var userId = _currentUser.IsAuthenticated ? _currentUser.Id : null;

            foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        if (entry.Property(nameof(BaseEntity.CreatedById)).CurrentValue is null)
                            entry.Property(nameof(BaseEntity.CreatedById)).CurrentValue = userId;
                        if (userId != null)
                            entry.Property(nameof(BaseEntity.UpdateById)).CurrentValue = userId;
                        break;

                    case EntityState.Modified:
                        if (userId != null)
                        {
                            entry.Property(nameof(BaseEntity.UpdateById)).CurrentValue = userId;
                            entry.Property(nameof(BaseEntity.LastUpdated)).CurrentValue = DateTime.UtcNow;
                        }
                        break;
                }
            }
        }

        private void EnforceCompanyIsolation(DbContext context)
        {
            var currentCompanyId = _tenantContext.CompanyId;

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.Entity is not ICompanyOwnedEntity owned)
                    continue;

                // Chỉ guard write đang chờ (DetectChanges đã chạy trước interceptor nên state là cuối).
                // Unchanged/Detached = chỉ đọc, không phải write — bỏ qua để luồng chỉ đọc
                // vô tình track entity (vd. query không AsNoTracking) không bị fail-closed nhầm.
                if (entry.State is EntityState.Unchanged or EntityState.Detached)
                    continue;

                if (!currentCompanyId.HasValue)
                    throw new UnauthorizedAccessException(
                        "Không có tenant context; từ chối ghi dữ liệu company-owned. " +
                        "User thiếu CompanyId hoặc thao tác cross-tenant chưa mở tenant scope tường minh.");

                switch (entry.State)
                {
                    case EntityState.Added:
                        if (owned.CompanyId.HasValue && owned.CompanyId != currentCompanyId)
                            throw new UnauthorizedAccessException("Không thể tạo dữ liệu cho cửa hàng khác.");
                        owned.CompanyId = currentCompanyId;
                        break;

                    case EntityState.Modified:
                        var companyProperty = entry.Property(nameof(ICompanyOwnedEntity.CompanyId));
                        if (companyProperty.IsModified
                            && (Guid?)companyProperty.OriginalValue != owned.CompanyId)
                            throw new UnauthorizedAccessException("Không được thay đổi cửa hàng của dữ liệu.");

                        if (owned.CompanyId != currentCompanyId)
                            throw new UnauthorizedAccessException("Không thể sửa dữ liệu của cửa hàng khác.");
                        break;

                    case EntityState.Deleted:
                        if (owned.CompanyId != currentCompanyId)
                            throw new UnauthorizedAccessException("Không thể xóa dữ liệu của cửa hàng khác.");
                        break;
                }
            }
        }
    }
}
