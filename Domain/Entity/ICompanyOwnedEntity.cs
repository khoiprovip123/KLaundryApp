namespace Domain.Entity;

/// <summary>
/// Marker cho entity nghiệp vụ thuộc một company (tenant dữ liệu).
/// LaundryDbContext dùng interface này để áp global query filter (đọc) và
/// write-side guard (thêm/sửa/xóa) tập trung — không phải nhớ filter ở từng query.
/// </summary>
public interface ICompanyOwnedEntity
{
    Guid? CompanyId { get; set; }
}
