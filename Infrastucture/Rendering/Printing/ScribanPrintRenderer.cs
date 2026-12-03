using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Application.Printing.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using LHK.Share.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Scriban;
using Scriban.Runtime;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Render pipeline: resolve template → assignment → published version → paper → data provider →
/// compile (cache theo VersionId) → render Scriban → bọc layout theo khổ giấy → HTML.
/// Không query dữ liệu nghiệp vụ ở đây; chỉ template config + gọi DataProvider.
/// </summary>
public sealed class ScribanPrintRenderer : IPrintRenderer
{
    private const string CacheKeyPrefix = "printing:compiled:";

    private readonly LaundryDbContext _db;
    private readonly IPrintDocumentRegistry _registry;
    private readonly IMemoryCache _cache;
    private readonly IWorkContext _workContext;
    private readonly ILogger<ScribanPrintRenderer> _logger;

    public ScribanPrintRenderer(
        LaundryDbContext db,
        IPrintDocumentRegistry registry,
        IMemoryCache cache,
        IWorkContext workContext,
        ILogger<ScribanPrintRenderer> logger)
    {
        _db = db;
        _registry = registry;
        _cache = cache;
        _workContext = workContext;
        _logger = logger;
    }

    public async Task<PrintRenderResult> RenderAsync(PrintRenderRequest request, CancellationToken cancellationToken)
    {
        if (_workContext.CompanyId == null)
            throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.");

        var definition = _registry.Find(request.TemplateCode)
            ?? throw new UserFriendlyException($"Chưa có định nghĩa tài liệu cho code '{request.TemplateCode}'.");

        // Global query filter đã giới hạn template của company hiện tại + template global.
        var template = await _db.PrintDocumentTemplates.AsNoTracking()
            .Where(t => t.Code == request.TemplateCode && t.IsActive)
            .OrderByDescending(t => t.CompanyId != null)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new UserFriendlyException("Không tìm thấy template cho loại tài liệu này.");

        var assignment = await _db.PrintTemplateAssignments.AsNoTracking()
            .Where(a => a.TemplateId == template.Id && a.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        PrintDocumentTemplateVersion? version = null;
        PrintPaperProfile? paper = null;

        if (assignment != null)
        {
            version = await _db.PrintDocumentTemplateVersions.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == assignment.TemplateVersionId, cancellationToken);
            paper = await _db.PrintPaperProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == assignment.PaperProfileId, cancellationToken);
        }

        version ??= await _db.PrintDocumentTemplateVersions.AsNoTracking()
            .Where(v => v.TemplateId == template.Id && v.Status == PrintConstants.VersionStatus.Published)
            .OrderByDescending(v => v.Version)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new UserFriendlyException("Template chưa có phiên bản nào được publish.");

        paper = await ResolvePaperAsync(request.PaperCode, definition, paper, cancellationToken);

        return await RenderCoreAsync(template.Code, version, definition, request.RecordId, request.Variant, paper, cancellationToken);
    }

    public async Task<PrintRenderResult> RenderVersionAsync(Guid versionId, Guid? recordId, string? paperCode, CancellationToken cancellationToken)
    {
        if (_workContext.CompanyId == null)
            throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.");

        var version = await _db.PrintDocumentTemplateVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken)
            ?? throw new UserFriendlyException("Không tìm thấy version.");

        var template = await _db.PrintDocumentTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == version.TemplateId, cancellationToken)
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var definition = _registry.Find(template.Code)
            ?? throw new UserFriendlyException($"Chưa có định nghĩa tài liệu cho code '{template.Code}'.");

        var paper = await ResolvePaperAsync(paperCode, definition, null, cancellationToken);

        return await RenderCoreAsync(template.Code, version, definition, recordId, null, paper, cancellationToken);
    }

    public void InvalidateCache(Guid versionId) => _cache.Remove(CacheKeyPrefix + versionId);

    private async Task<PrintPaperProfile> ResolvePaperAsync(
        string? requestedCode,
        IPrintDocumentDefinition definition,
        PrintPaperProfile? fallback,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedCode))
        {
            var byCode = await _db.PrintPaperProfiles.AsNoTracking()
                .Where(p => p.Code == requestedCode)
                .OrderByDescending(p => p.CompanyId != null)
                .FirstOrDefaultAsync(cancellationToken);
            if (byCode != null)
                return byCode;
        }

        if (fallback != null)
            return fallback;

        // Ưu tiên khổ được definition hỗ trợ, rồi tới bất kỳ khổ nào.
        var profiles = await _db.PrintPaperProfiles.AsNoTracking()
            .OrderByDescending(p => p.CompanyId != null)
            .ToListAsync(cancellationToken);

        var preferred = profiles.FirstOrDefault(p =>
            definition.SupportedPaperCodes.Any(c => string.Equals(c, p.Code, StringComparison.OrdinalIgnoreCase)));

        return preferred ?? profiles.FirstOrDefault()
            ?? throw new UserFriendlyException("Chưa có khổ giấy. Hãy tạo Paper Profile trước.");
    }

    private async Task<PrintRenderResult> RenderCoreAsync(
        string templateCode,
        PrintDocumentTemplateVersion version,
        IPrintDocumentDefinition definition,
        Guid? recordId,
        string? variant,
        PrintPaperProfile paper,
        CancellationToken cancellationToken)
    {
        var data = await definition.DataProvider.GetDataAsync(recordId, variant, cancellationToken)
            ?? throw new UserFriendlyException("Không có dữ liệu để render.");

        var compiled = GetCompiledTemplate(version);
        var model = ScriptModelBuilder.Build(data);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(PrintConstants.RenderTimeoutSeconds));

        var context = new TemplateContext
        {
            LoopLimit = PrintConstants.LoopLimit,
            RecursiveLimit = PrintConstants.RecursiveLimit,
            CancellationToken = timeout.Token,
            // camelCase cho imported functions (Money → money), ScriptObject keys đã camelCase sẵn.
            MemberRenamer = member => char.ToLowerInvariant(member.Name[0]) + member.Name.Substring(1),
            EnableRelaxedMemberAccess = true, // field thiếu/null → rỗng thay vì throw (null-safe access)
        };
        context.PushGlobal(new ScriptObject { ["o"] = model });
        context.BuiltinObject.Import("money", new Func<decimal, string>(PrintFunctions.Money));
        context.BuiltinObject.Import("fmt_date", new Func<DateTime, string, string>(PrintFunctions.Date));

        string body;
        try
        {
            body = await compiled.RenderAsync(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Print render failed. TemplateCode={TemplateCode} VersionId={VersionId} Version={Version}",
                templateCode, version.Id, version.Version);
            throw new UserFriendlyException("Không thể render template: " + ex.Message);
        }

        if (body.Length > PrintConstants.MaxRenderedHtmlLength)
            throw new UserFriendlyException("Nội dung render vượt giới hạn cho phép.");

        return new PrintRenderResult
        {
            Html = BuildLayout(body, paper, version.CssContent),
            TemplateCode = templateCode,
            TemplateVersion = version.Version,
            PaperProfileCode = paper.Code,
        };
    }

    private Template GetCompiledTemplate(PrintDocumentTemplateVersion version)
    {
        // Chỉ cache version đã Published (nội dung bất biến). Draft compile lại mỗi lần preview.
        if (version.Status != PrintConstants.VersionStatus.Published)
            return Compile(version);

        var key = CacheKeyPrefix + version.Id;
        if (_cache.TryGetValue(key, out Template? cached) && cached != null)
            return cached;

        var compiled = Compile(version);
        _cache.Set(key, compiled, TimeSpan.FromHours(12));
        return compiled;
    }

    private static Template Compile(PrintDocumentTemplateVersion version)
    {
        var template = Template.Parse(version.Content ?? string.Empty);
        if (template.HasErrors)
            throw new UserFriendlyException("Template lỗi: " + string.Join(" | ", template.Messages));
        return template;
    }

    private static string BuildLayout(string body, PrintPaperProfile paper, string? extraCss)
    {
        var invariant = CultureInfo.InvariantCulture;
        var width = paper.WidthMm.ToString("0.##", invariant);
        var height = paper.HeightMm.ToString("0.##", invariant);

        var css = new StringBuilder();
        var t = paper.MarginTopMm.ToString("0.##", invariant);
        var r = paper.MarginRightMm.ToString("0.##", invariant);
        var b = paper.MarginBottomMm.ToString("0.##", invariant);
        var l = paper.MarginLeftMm.ToString("0.##", invariant);

        css.AppendLine("@page {");
        css.AppendLine($"  size: {width}mm {height}mm;");
        css.AppendLine($"  margin: {t}mm {r}mm {b}mm {l}mm;");
        css.AppendLine("}");
        css.AppendLine("* { box-sizing: border-box; }");
        css.AppendLine("html, body { margin: 0; }");
        // Trên màn hình (preview): body mang padding = lề giấy để xem giống bản in thật.
        // Khi in thật: @page đảm nhiệm lề, body về 0.
        css.AppendLine($"body {{ padding: {t}mm {r}mm {b}mm {l}mm; }}");
        css.AppendLine("body { font-family: 'Segoe UI', Roboto, Arial, sans-serif; font-size: 12px; color: #111; line-height: 1.45; background: #fff; }");
        css.AppendLine("h1, h2, h3 { margin: 0 0 6px; }");
        css.AppendLine(".doc-header { display: flex; justify-content: space-between; gap: 16px; margin-bottom: 12px; }");
        css.AppendLine(".muted { color: #666; }");
        css.AppendLine(".items { width: 100%; border-collapse: collapse; margin-top: 8px; }");
        css.AppendLine(".items th, .items td { border: 1px solid #d0d7de; padding: 6px 8px; }");
        css.AppendLine(".items th { background: #f3f4f6; text-align: left; }");
        css.AppendLine(".right { text-align: right; }");
        css.AppendLine(".center { text-align: center; }");
        css.AppendLine(".totals { margin-top: 10px; width: 100%; }");
        css.AppendLine(".totals td { padding: 4px 8px; }");
        css.AppendLine(".total-strong { font-weight: 700; font-size: 14px; }");
        css.AppendLine("@media print { .no-print { display: none !important; } body { padding: 0; } }");
        if (!string.IsNullOrWhiteSpace(extraCss))
            css.AppendLine(extraCss);

        return $@"<!DOCTYPE html>
<html lang=""vi"">
<head>
<meta charset=""utf-8"" />
<meta name=""viewport"" content=""width=device-width, initial-scale=1"" />
<title>Print</title>
<style>
{css}
</style>
</head>
<body>
{body}
</body>
</html>";
    }
}
