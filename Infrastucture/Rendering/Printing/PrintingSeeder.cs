using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Seed dữ liệu nền tối thiểu cho module Printing: khổ giấy toàn cục + template mặc định
/// laundry_invoice (global, published). Idempotent; chạy lúc startup.
/// </summary>
public static class PrintingSeeder
{
    public static async Task EnsureSeededAsync(IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr))
            return;

        var options = new DbContextOptionsBuilder<LaundryDbContext>()
            .UseNpgsql(connStr)
            .Options;

        // Context riêng, tenant cố định — không qua DI/interceptor; chỉ ghi dữ liệu global.
        using var db = new LaundryDbContext(options, new FixedTenantContext(Guid.Empty));

        var existingPaperCodes = await db.PrintPaperProfiles
            
            .Where(p => p.CompanyId == null)
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        foreach (var (code, name, width, height) in PrintConstants.DefaultPaperProfiles)
        {
            if (existingPaperCodes.Contains(code))
                continue;

            db.PrintPaperProfiles.Add(new PrintPaperProfile
            {
                Code = code,
                Name = name,
                WidthMm = width,
                HeightMm = height,
                Orientation = PrintConstants.Orientation.Portrait,
                MarginTopMm = PrintConstants.DefaultMarginMm,
                MarginRightMm = PrintConstants.DefaultMarginMm,
                MarginBottomMm = PrintConstants.DefaultMarginMm,
                MarginLeftMm = PrintConstants.DefaultMarginMm,
                CompanyId = null,
            });
        }

        var template = await db.PrintDocumentTemplates
            
            .FirstOrDefaultAsync(t => t.CompanyId == null && t.Code == LaundryInvoiceDefinition.CodeValue, cancellationToken);

        if (template == null)
        {
            template = new PrintDocumentTemplate
            {
                Code = LaundryInvoiceDefinition.CodeValue,
                Name = "Hóa đơn giặt ủi mặc định",
                Description = "Template mặc định dùng chung cho mọi cửa hàng.",
                IsActive = true,
                CompanyId = null,
            };
            db.PrintDocumentTemplates.Add(template);

            db.PrintDocumentTemplateVersions.Add(new PrintDocumentTemplateVersion
            {
                Template = template,
                Version = 1,
                Content = DefaultLaundryInvoiceTemplate.Content,
                Status = PrintConstants.VersionStatus.Published,
                PublishedTime = DateTime.UtcNow,
                CompanyId = null,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed class FixedTenantContext(Guid companyId) : ITenantContext
    {
        public Guid? CompanyId { get; } = companyId;
    }
}
