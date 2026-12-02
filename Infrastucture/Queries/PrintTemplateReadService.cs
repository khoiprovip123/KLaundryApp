using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.PrintTemplates.Abstractions;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class PrintTemplateReadService : IPrintTemplateReadService
    {
        private readonly LaundryDbContext _dbContext;

        public PrintTemplateReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<PrintTemplateDto>> GetPrintTemplatesAsync(
            string? templateType,
            CancellationToken cancellationToken)
        {
            // Global query filter đã trả template của company hiện tại + template global (CompanyId == null).
            var query = _dbContext.PrintTemplates
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(templateType))
            {
                query = query.Where(t => t.TemplateType == templateType);
            }

            return await query
                .OrderByDescending(t => t.CompanyId.HasValue) // Ưu tiên template của company trước
                .ThenByDescending(t => t.IsDefault)
                .ThenBy(t => t.Name)
                .Select(t => new PrintTemplateDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    TemplateType = t.TemplateType,
                    HtmlTemplate = t.HtmlTemplate,
                    CssStyles = t.CssStyles,
                    IsActive = t.IsActive,
                    IsDefault = t.IsDefault,
                    Description = t.Description,
                    CompanyId = t.CompanyId,
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<PrintTemplateDto?> GetPrintTemplateByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            // Chỉ dựa vào global query filter của DbContext (CompanyId == null hoặc == company hiện tại).
            return await _dbContext.PrintTemplates
                .AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new PrintTemplateDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    TemplateType = t.TemplateType,
                    HtmlTemplate = t.HtmlTemplate,
                    CssStyles = t.CssStyles,
                    IsActive = t.IsActive,
                    IsDefault = t.IsDefault,
                    Description = t.Description,
                    CompanyId = t.CompanyId,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PrintTemplateDto?> GetActiveDefaultTemplateAsync(
            string templateType,
            CancellationToken cancellationToken)
        {
            // Cùng logic PrintTemplateService.GetActiveTemplateAsync: active, company ưu tiên trước global,
            // rồi IsDefault desc. Phạm vi company + global do global query filter đảm bảo.
            return await _dbContext.PrintTemplates
                .AsNoTracking()
                .Where(t => t.TemplateType == templateType
                    && t.IsActive)
                .OrderByDescending(t => t.CompanyId.HasValue) // Ưu tiên template của company trước
                .ThenByDescending(t => t.IsDefault)
                .Select(t => new PrintTemplateDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    TemplateType = t.TemplateType,
                    HtmlTemplate = t.HtmlTemplate,
                    CssStyles = t.CssStyles,
                    IsActive = t.IsActive,
                    IsDefault = t.IsDefault,
                    Description = t.Description,
                    CompanyId = t.CompanyId,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
