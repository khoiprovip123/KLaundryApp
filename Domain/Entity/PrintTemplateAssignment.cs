namespace Domain.Entity;

/// <summary>
/// Chọn version + khổ giấy đang dùng cho một template trong phạm vi company.
/// Mỗi template chỉ có một assignment IsDefault = true.
/// </summary>
public class PrintTemplateAssignment : BaseEntity, ICompanyOwnedEntity
{
    public Guid TemplateId { get; set; }
    public PrintDocumentTemplate? Template { get; set; }

    public Guid TemplateVersionId { get; set; }
    public PrintDocumentTemplateVersion? TemplateVersion { get; set; }

    public Guid PaperProfileId { get; set; }
    public PrintPaperProfile? PaperProfile { get; set; }

    public bool IsDefault { get; set; } = true;

    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
}
