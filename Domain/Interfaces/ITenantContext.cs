using System;

namespace Domain.Interfaces;

/// <summary>
/// Tenant scope hiện tại — nguồn duy nhất cho global query filter và write guard.
/// DbContext chỉ phụ thuộc abstraction này (thuần dữ liệu), không phụ thuộc authorization
/// (IWorkContext/IsSuperAdmin). Fail-closed: CompanyId = null → đọc trả 0 bản ghi,
/// ghi bị SaveChangesInterceptor từ chối.
/// </summary>
public interface ITenantContext
{
    Guid? CompanyId { get; }
}
