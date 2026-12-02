namespace Domain.Entity;

/// <summary>
/// Marker cho entity nghiệp vụ thuộc một company (tenant dữ liệu).
/// LaundryDbContext dùng interface này để áp global query filter (đọc, fail-closed theo ITenantContext);
/// write-side guard (thêm/sửa/xóa) nằm ở TenantIsolationInterceptor — không phải nhớ filter ở từng query.
/// </summary>
public interface ICompanyOwnedEntity
{
    Guid? CompanyId { get; set; }
}
