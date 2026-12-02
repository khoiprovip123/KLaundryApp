using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.PrintTemplates.Abstractions
{
    /// <summary>
    /// Read-side của PrintTemplate. Template company-scoped + template global
    /// (CompanyId == null dùng chung) nên danh sách lọc theo companyId truyền tường minh.
    /// Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// </summary>
    public interface IPrintTemplateReadService
    {
        Task<List<PrintTemplateDto>> GetPrintTemplatesAsync(
            Guid companyId,
            string? templateType,
            CancellationToken cancellationToken);

        /// <summary>
        /// Trả null khi không tồn tại. Chỉ áp global query filter hiện có của DbContext
        /// (CompanyId == null hoặc == company hiện tại), không thêm check cross-company.
        /// </summary>
        Task<PrintTemplateDto?> GetPrintTemplateByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

        /// <summary>
        /// Template active mặc định theo loại, company-scoped ưu tiên trước global
        /// (same logic as PrintTemplateService.GetActiveTemplateAsync: IsActive,
        /// CompanyId == companyId || null, sort CompanyId.HasValue desc → IsDefault desc).
        /// Trả null khi không có.
        /// </summary>
        Task<PrintTemplateDto?> GetActiveDefaultTemplateAsync(
            Guid companyId,
            string templateType,
            CancellationToken cancellationToken);
    }
}
