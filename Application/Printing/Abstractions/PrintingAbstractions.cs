using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Printing.Abstractions;

/// <summary>Một field/keyword được phép dùng trong template (metadata cho Keyword Picker + validation).</summary>
public sealed record PrintFieldDescriptor(string Path, string Label, string DataType, string? Description = null);

/// <summary>Chuẩn bị dữ liệu in (business data → Print DTO). Không truyền Entity/DbContext vào template.</summary>
public interface IPrintDataProvider
{
    /// <param name="recordId">Id bản ghi nghiệp vụ. Null → dùng dữ liệu mẫu cho preview.</param>
    /// <param name="variant">Biến thể in (vd. Receive/Delivery) nếu loại tài liệu hỗ trợ; null = mặc định.</param>
    Task<object?> GetDataAsync(Guid? recordId, string? variant, CancellationToken cancellationToken);
}

/// <summary>
/// Định nghĩa một loại tài liệu có thể in. Developer thêm loại mới = tạo definition + provider
/// và đăng ký DI; không sửa renderer/editor.
/// </summary>
public interface IPrintDocumentDefinition
{
    string Code { get; }
    string Name { get; }
    string Description { get; }
    Type ModelType { get; }
    IReadOnlyList<string> SupportedPaperCodes { get; }
    IReadOnlyList<PrintFieldDescriptor> Fields { get; }
    IPrintDataProvider DataProvider { get; }
}

public interface IPrintDocumentRegistry
{
    IReadOnlyList<IPrintDocumentDefinition> All();
    IPrintDocumentDefinition? Find(string code);
}

/// <summary>Registry đơn giản tra theo Code (không dynamic assembly loading). Scoped theo request.</summary>
public sealed class PrintDocumentRegistry : IPrintDocumentRegistry
{
    private readonly Dictionary<string, IPrintDocumentDefinition> _byCode;

    public PrintDocumentRegistry(IEnumerable<IPrintDocumentDefinition> definitions)
    {
        _byCode = new Dictionary<string, IPrintDocumentDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in definitions)
            _byCode[definition.Code] = definition;
    }

    public IReadOnlyList<IPrintDocumentDefinition> All() => _byCode.Values.ToList();

    public IPrintDocumentDefinition? Find(string code) =>
        _byCode.TryGetValue(code, out var definition) ? definition : null;
}

public sealed class PrintValidationResult
{
    public bool IsValid { get; init; }
    public List<string> Errors { get; init; } = new();

    public static PrintValidationResult Ok() => new() { IsValid = true };
    public static PrintValidationResult Fail(params string[] errors) => new() { IsValid = false, Errors = errors.ToList() };
    public static PrintValidationResult Fail(IEnumerable<string> errors) => new() { IsValid = false, Errors = errors.ToList() };
}

/// <summary>Compile + kiểm tra template Scriban (impl ở Infrastructure; Application không kéo Scriban).</summary>
public interface IPrintTemplateValidator
{
    PrintValidationResult Validate(string content, IPrintDocumentDefinition definition);
}

public sealed class PrintRenderRequest
{
    public string TemplateCode { get; set; } = string.Empty;
    public Guid? RecordId { get; set; }
    public string? PaperCode { get; set; }
    /// <summary>Biến thể in (vd. Receive/Delivery) — chuyển cho DataProvider.</summary>
    public string? Variant { get; set; }
}

public sealed class PrintRenderResult
{
    public string Html { get; set; } = string.Empty;
    public string TemplateCode { get; set; } = string.Empty;
    public int TemplateVersion { get; set; }
    public string PaperProfileCode { get; set; } = string.Empty;
}

/// <summary>
/// Render HTML hoàn chỉnh từ template + dữ liệu. Preview/PrintTest/Print đều dùng chung.
/// Company/Tenant luôn lấy từ execution context bên trong impl, không tin client.
/// </summary>
public interface IPrintRenderer
{
    Task<PrintRenderResult> RenderAsync(PrintRenderRequest request, CancellationToken cancellationToken);

    /// <summary>Preview một version cụ thể (kể cả Draft) — dùng chung pipeline, không duplicate logic.</summary>
    Task<PrintRenderResult> RenderVersionAsync(Guid versionId, Guid? recordId, string? paperCode, CancellationToken cancellationToken);

    /// <summary>Xoá compiled template cache khi publish/rollback.</summary>
    void InvalidateCache(Guid versionId);
}

/// <summary>Cache compiled template theo VersionId (impl: IMemoryCache).</summary>
public interface IPrintTemplateCache
{
    void Invalidate(Guid versionId);
}
