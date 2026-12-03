using Domain.Constants;

namespace Domain.Entity;

/// <summary>
/// Một phiên bản nội dung (HTML + Scriban) của template. Version đã Published là bất biến:
/// chỉnh sửa phải tạo Draft mới; rollback = publish lại nội dung version cũ (tạo version mới).
/// </summary>
public class PrintDocumentTemplateVersion : BaseEntity, ICompanyOwnedEntity
{
    public Guid TemplateId { get; set; }
    public PrintDocumentTemplate? Template { get; set; }

    /// <summary>Số version tăng dần trong phạm vi một template.</summary>
    public int Version { get; set; }

    /// <summary>Nội dung HTML + Scriban.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>CSS bổ sung cho riêng version (không bắt buộc).</summary>
    public string? CssContent { get; set; }

    public string Status { get; set; } = PrintConstants.VersionStatus.Draft;

    public DateTime? PublishedTime { get; set; }
    public string? PublishedBy { get; set; }

    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    public bool IsDraft => Status == PrintConstants.VersionStatus.Draft;

    public void UpdateContent(string content, string? cssContent)
    {
        if (!IsDraft)
            throw new InvalidOperationException("Chỉ được sửa phiên bản Draft. Published version là bất biến.");

        Content = content;
        CssContent = cssContent;
    }

    public void Publish(string? publishedBy, DateTime now)
    {
        if (Status == PrintConstants.VersionStatus.Published)
            return;

        Status = PrintConstants.VersionStatus.Published;
        PublishedTime = now;
        PublishedBy = publishedBy;
    }

    public void Archive()
    {
        if (Status == PrintConstants.VersionStatus.Published)
            Status = PrintConstants.VersionStatus.Archived;
    }
}
