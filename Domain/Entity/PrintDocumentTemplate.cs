namespace Domain.Entity;

/// <summary>
/// Một loại tài liệu có thể in (hóa đơn giặt, phiếu thu, ...).
/// <see cref="Code"/> ổn định (laundry_invoice, payment_receipt...), dùng để gắn với
/// Print Document Definition ở tầng Application; không phụ thuộc tên hiển thị.
/// CompanyId = null → template dùng chung (global).
/// </summary>
public class PrintDocumentTemplate : BaseEntity, ICompanyOwnedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    public ICollection<PrintDocumentTemplateVersion> Versions { get; set; } = new List<PrintDocumentTemplateVersion>();

    public void UpdateDetails(string name, string? description, bool isActive)
    {
        Name = name;
        Description = description;
        IsActive = isActive;
    }
}
