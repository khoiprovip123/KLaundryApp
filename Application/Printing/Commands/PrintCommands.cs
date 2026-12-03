using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Printing.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Printing.Commands;

internal static class PrintCommandSupport
{
    public static Guid RequireCompany(IWorkContext workContext)
        => workContext.CompanyId ?? throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.");

    public static string? UserId(IWorkContext workContext)
        => workContext.IsAuthenticated ? workContext.UserId : null;

    public static void Touch(BaseEntity entity, string? userId)
    {
        entity.UpdateById = userId;
    }

    public static IReadOnlyList<string> ValidateCode(string code)
    {
        code = (code ?? string.Empty).Trim();
        if (code.Length is < 2 or > 100)
            return new[] { "Code phải từ 2 đến 100 ký tự." };
        if (!code.All(c => char.IsLetterOrDigit(c) || c is '_' or '-' or '.'))
            return new[] { "Code chỉ gồm chữ, số, '_', '-' hoặc '.'." };
        return Array.Empty<string>();
    }
}

// ── Template ──────────────────────────────────────────────────────────────────

public class CreatePrintDocumentTemplateCommand : IRequest<Guid>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? CssContent { get; set; }
}

public class CreatePrintDocumentTemplateCommandHandler : IRequestHandler<CreatePrintDocumentTemplateCommand, Guid>
{
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IWorkContext _workContext;

    public CreatePrintDocumentTemplateCommandHandler(
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IWorkContext workContext)
    {
        _templates = templates;
        _versions = versions;
        _workContext = workContext;
    }

    public async Task<Guid> Handle(CreatePrintDocumentTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = PrintCommandSupport.RequireCompany(_workContext);
        var code = (request.Code ?? string.Empty).Trim();
        var errors = PrintCommandSupport.ValidateCode(code).ToList();
        if (string.IsNullOrWhiteSpace(request.Name))
            errors.Add("Tên template không được để trống.");
        if (errors.Count > 0)
            throw new UserFriendlyException(string.Join(" ", errors));

        var existing = await _templates.SearchAsync();
        if (existing.Any(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase)))
            throw new UserFriendlyException($"Code '{code}' đã tồn tại.");

        var userId = PrintCommandSupport.UserId(_workContext);
        var template = new PrintDocumentTemplate
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description,
            IsActive = true,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _templates.InsertAsync(template);

        var version = new PrintDocumentTemplateVersion
        {
            TemplateId = template.Id,
            Version = 1,
            Content = request.Content ?? string.Empty,
            CssContent = request.CssContent,
            Status = PrintConstants.VersionStatus.Draft,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _versions.InsertAsync(version);

        return template.Id;
    }
}

public class UpdatePrintDocumentTemplateCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class UpdatePrintDocumentTemplateCommandHandler : IRequestHandler<UpdatePrintDocumentTemplateCommand, Unit>
{
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IWorkContext _workContext;

    public UpdatePrintDocumentTemplateCommandHandler(
        IAsyncRepository<PrintDocumentTemplate> templates,
        IWorkContext workContext)
    {
        _templates = templates;
        _workContext = workContext;
    }

    public async Task<Unit> Handle(UpdatePrintDocumentTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = (await _templates.SearchAsync(t => t.Id == request.Id)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new UserFriendlyException("Tên template không được để trống.");
        if (template.CompanyId == null)
            throw new UserFriendlyException("Không thể sửa template dùng chung.");

        template.UpdateDetails(request.Name.Trim(), request.Description, request.IsActive);
        PrintCommandSupport.Touch(template, PrintCommandSupport.UserId(_workContext));
        await _templates.UpdateAsync(template);
        return Unit.Value;
    }
}

// ── Version ───────────────────────────────────────────────────────────────────

public class CreatePrintTemplateVersionCommand : IRequest<Guid>
{
    public Guid TemplateId { get; set; }
    /// <summary>Tạo draft mới từ nội dung version này (rollback/duplicate). Null → nội dung rỗng.</summary>
    public Guid? FromVersionId { get; set; }
}

public class CreatePrintTemplateVersionCommandHandler : IRequestHandler<CreatePrintTemplateVersionCommand, Guid>
{
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IWorkContext _workContext;

    public CreatePrintTemplateVersionCommandHandler(
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IWorkContext workContext)
    {
        _templates = templates;
        _versions = versions;
        _workContext = workContext;
    }

    public async Task<Guid> Handle(CreatePrintTemplateVersionCommand request, CancellationToken cancellationToken)
    {
        var companyId = PrintCommandSupport.RequireCompany(_workContext);
        var template = (await _templates.SearchAsync(t => t.Id == request.TemplateId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var versions = await _versions.SearchAsync(v => v.TemplateId == template.Id);
        var next = versions.Count == 0 ? 1 : versions.Max(v => v.Version) + 1;

        // Không chỉ định nguồn → draft mới kế thừa nội dung bản đang phát hành (rồi bản mới nhất),
        // tránh tạo nháp trắng khiến giấy in trống.
        string content = string.Empty;
        string? css = null;
        if (request.FromVersionId.HasValue)
        {
            var source = versions.FirstOrDefault(v => v.Id == request.FromVersionId.Value)
                ?? throw new UserFriendlyException("Không tìm thấy version nguồn.");
            content = source.Content;
            css = source.CssContent;
        }
        else
        {
            var source = versions.OrderByDescending(v => v.Status == PrintConstants.VersionStatus.Published)
                .ThenByDescending(v => (v.Content ?? string.Empty).Length)
                .ThenByDescending(v => v.Version)
                .FirstOrDefault();
            content = source?.Content ?? string.Empty;
            css = source?.CssContent;
        }

        var userId = PrintCommandSupport.UserId(_workContext);
        var version = new PrintDocumentTemplateVersion
        {
            TemplateId = template.Id,
            Version = next,
            Content = content,
            CssContent = css,
            Status = PrintConstants.VersionStatus.Draft,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _versions.InsertAsync(version);
        return version.Id;
    }
}

public class UpdatePrintTemplateVersionCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? CssContent { get; set; }
}

public class UpdatePrintTemplateVersionCommandHandler : IRequestHandler<UpdatePrintTemplateVersionCommand, Unit>
{
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IWorkContext _workContext;

    public UpdatePrintTemplateVersionCommandHandler(
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IWorkContext workContext)
    {
        _versions = versions;
        _workContext = workContext;
    }

    public async Task<Unit> Handle(UpdatePrintTemplateVersionCommand request, CancellationToken cancellationToken)
    {
        var version = (await _versions.SearchAsync(v => v.Id == request.Id)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy version.");
        if (version.CompanyId == null)
            throw new UserFriendlyException("Không thể sửa template dùng chung.");

        if ((request.Content ?? string.Empty).Length > PrintConstants.MaxTemplateContentLength)
            throw new UserFriendlyException($"Nội dung template vượt giới hạn {PrintConstants.MaxTemplateContentLength:N0} ký tự.");

        try
        {
            version.UpdateContent(request.Content ?? string.Empty, request.CssContent);
        }
        catch (InvalidOperationException ex)
        {
            throw new UserFriendlyException(ex.Message);
        }

        PrintCommandSupport.Touch(version, PrintCommandSupport.UserId(_workContext));
        await _versions.UpdateAsync(version);
        return Unit.Value;
    }
}

// ── Publish / rollback ────────────────────────────────────────────────────────

public class PublishPrintTemplateVersionCommand : IRequest<Unit>
{
    public Guid VersionId { get; set; }
    public Guid? PaperProfileId { get; set; }
}

public class PublishPrintTemplateVersionCommandHandler : IRequestHandler<PublishPrintTemplateVersionCommand, Unit>
{
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintTemplateAssignment> _assignments;
    private readonly IAsyncRepository<PrintPaperProfile> _papers;
    private readonly IPrintDocumentRegistry _registry;
    private readonly IPrintTemplateValidator _validator;
    private readonly IPrintRenderer _renderer;
    private readonly IWorkContext _workContext;

    public PublishPrintTemplateVersionCommandHandler(
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintTemplateAssignment> assignments,
        IAsyncRepository<PrintPaperProfile> papers,
        IPrintDocumentRegistry registry,
        IPrintTemplateValidator validator,
        IPrintRenderer renderer,
        IWorkContext workContext)
    {
        _versions = versions;
        _templates = templates;
        _assignments = assignments;
        _papers = papers;
        _registry = registry;
        _validator = validator;
        _renderer = renderer;
        _workContext = workContext;
    }

    public async Task<Unit> Handle(PublishPrintTemplateVersionCommand request, CancellationToken cancellationToken)
    {
        var companyId = PrintCommandSupport.RequireCompany(_workContext);
        var version = (await _versions.SearchAsync(v => v.Id == request.VersionId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy version.");
        if (version.CompanyId != companyId)
            throw new UserFriendlyException("Không thể publish template này.");
        var template = (await _templates.SearchAsync(t => t.Id == version.TemplateId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var definition = _registry.Find(template.Code)
            ?? throw new UserFriendlyException($"Chưa có định nghĩa tài liệu cho code '{template.Code}'.");

        var validation = _validator.Validate(version.Content, definition);
        if (!validation.IsValid)
            throw new UserFriendlyException("Template không hợp lệ: " + string.Join(" | ", validation.Errors));

        var userId = PrintCommandSupport.UserId(_workContext);
        var now = DateTime.UtcNow;

        var allVersions = await _versions.SearchAsync(v => v.TemplateId == template.Id);
        foreach (var published in allVersions.Where(v => v.Status == PrintConstants.VersionStatus.Published && v.Id != version.Id))
        {
            published.Archive();
            PrintCommandSupport.Touch(published, userId);
            await _versions.UpdateAsync(published);
        }

        version.Publish(userId, now);
        PrintCommandSupport.Touch(version, userId);
        await _versions.UpdateAsync(version);

        await UpsertDefaultAssignmentAsync(template, version, request.PaperProfileId, definition, companyId, userId);

        _renderer.InvalidateCache(version.Id);
        return Unit.Value;
    }

    private async Task UpsertDefaultAssignmentAsync(
        PrintDocumentTemplate template,
        PrintDocumentTemplateVersion version,
        Guid? requestedPaperId,
        IPrintDocumentDefinition definition,
        Guid companyId,
        string? userId)
    {
        var existing = (await _assignments.SearchAsync(a => a.TemplateId == template.Id && a.IsDefault))
            .FirstOrDefault();

        var paperId = requestedPaperId ?? existing?.PaperProfileId;
        if (!paperId.HasValue)
        {
            var papers = await _papers.SearchAsync();
            var preferred = papers.FirstOrDefault(p =>
                definition.SupportedPaperCodes.Any(c => string.Equals(c, p.Code, StringComparison.OrdinalIgnoreCase)));
            paperId = preferred?.Id
                ?? throw new UserFriendlyException("Chưa có khổ giấy phù hợp. Hãy tạo Paper Profile trước.");
        }

        if (existing != null)
        {
            existing.TemplateVersionId = version.Id;
            existing.PaperProfileId = paperId.Value;
            PrintCommandSupport.Touch(existing, userId);
            await _assignments.UpdateAsync(existing);
            return;
        }

        await _assignments.InsertAsync(new PrintTemplateAssignment
        {
            TemplateId = template.Id,
            TemplateVersionId = version.Id,
            PaperProfileId = paperId.Value,
            IsDefault = true,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        });
    }
}

public class RollbackPrintTemplateVersionCommand : IRequest<Guid>
{
    public Guid VersionId { get; set; }
}

/// <summary>
/// Rollback không sửa version cũ: tạo draft mới từ nội dung version được chọn rồi publish version mới.
/// </summary>
public class RollbackPrintTemplateVersionCommandHandler : IRequestHandler<RollbackPrintTemplateVersionCommand, Guid>
{
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IWorkContext _workContext;
    private readonly IMediator _mediator;

    public RollbackPrintTemplateVersionCommandHandler(
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IAsyncRepository<PrintDocumentTemplate> templates,
        IWorkContext workContext,
        IMediator mediator)
    {
        _versions = versions;
        _templates = templates;
        _workContext = workContext;
        _mediator = mediator;
    }

    public async Task<Guid> Handle(RollbackPrintTemplateVersionCommand request, CancellationToken cancellationToken)
    {
        var source = (await _versions.SearchAsync(v => v.Id == request.VersionId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy version.");
        var template = (await _templates.SearchAsync(t => t.Id == source.TemplateId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var allVersions = await _versions.SearchAsync(v => v.TemplateId == template.Id);
        var next = allVersions.Max(v => v.Version) + 1;
        var userId = PrintCommandSupport.UserId(_workContext);

        var draft = new PrintDocumentTemplateVersion
        {
            TemplateId = template.Id,
            Version = next,
            Content = source.Content,
            CssContent = source.CssContent,
            Status = PrintConstants.VersionStatus.Draft,
            CompanyId = template.CompanyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _versions.InsertAsync(draft);

        await _mediator.Send(new PublishPrintTemplateVersionCommand { VersionId = draft.Id }, cancellationToken);
        return draft.Id;
    }
}

// ── Paper profiles ────────────────────────────────────────────────────────────

public class CreatePrintPaperProfileCommand : IRequest<Guid>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal WidthMm { get; set; }
    public decimal HeightMm { get; set; }
    public string Orientation { get; set; } = PrintConstants.Orientation.Portrait;
    public decimal MarginTopMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginRightMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginBottomMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginLeftMm { get; set; } = PrintConstants.DefaultMarginMm;
}

public class CreatePrintPaperProfileCommandHandler : IRequestHandler<CreatePrintPaperProfileCommand, Guid>
{
    private readonly IAsyncRepository<PrintPaperProfile> _papers;
    private readonly IWorkContext _workContext;

    public CreatePrintPaperProfileCommandHandler(IAsyncRepository<PrintPaperProfile> papers, IWorkContext workContext)
    {
        _papers = papers;
        _workContext = workContext;
    }

    public async Task<Guid> Handle(CreatePrintPaperProfileCommand request, CancellationToken cancellationToken)
    {
        var companyId = PrintCommandSupport.RequireCompany(_workContext);
        Validate(request.Code, request.WidthMm, request.HeightMm, request.Orientation);

        var all = await _papers.SearchAsync();
        if (all.Any(p => string.Equals(p.Code, request.Code.Trim(), StringComparison.OrdinalIgnoreCase)
                         && p.CompanyId == companyId))
            throw new UserFriendlyException($"Code khổ giấy '{request.Code}' đã tồn tại.");

        var userId = PrintCommandSupport.UserId(_workContext);
        var profile = new PrintPaperProfile
        {
            Code = request.Code.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            WidthMm = request.WidthMm,
            HeightMm = request.HeightMm,
            Orientation = request.Orientation,
            MarginTopMm = request.MarginTopMm,
            MarginRightMm = request.MarginRightMm,
            MarginBottomMm = request.MarginBottomMm,
            MarginLeftMm = request.MarginLeftMm,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _papers.InsertAsync(profile);
        return profile.Id;
    }

    internal static void Validate(string code, decimal width, decimal height, string orientation)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new UserFriendlyException("Code khổ giấy không được để trống.");
        if (!string.Equals(orientation, PrintConstants.Orientation.Portrait, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(orientation, PrintConstants.Orientation.Landscape, StringComparison.OrdinalIgnoreCase))
            throw new UserFriendlyException("Orientation chỉ nhận Portrait hoặc Landscape.");
        if (string.Equals(code.Trim(), PrintConstants.PaperCode.Custom, StringComparison.OrdinalIgnoreCase)
            && (width <= 0 || height <= 0))
            throw new UserFriendlyException("Khổ CUSTOM bắt buộc Width và Height > 0.");
        if (width <= 0 || height <= 0 || width > 5000 || height > 5000)
            throw new UserFriendlyException("Width/Height không hợp lệ (0–5000 mm).");
    }
}

public class UpdatePrintPaperProfileCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal WidthMm { get; set; }
    public decimal HeightMm { get; set; }
    public string Orientation { get; set; } = PrintConstants.Orientation.Portrait;
    public decimal MarginTopMm { get; set; }
    public decimal MarginRightMm { get; set; }
    public decimal MarginBottomMm { get; set; }
    public decimal MarginLeftMm { get; set; }
}

public class UpdatePrintPaperProfileCommandHandler : IRequestHandler<UpdatePrintPaperProfileCommand, Unit>
{
    private readonly IAsyncRepository<PrintPaperProfile> _papers;
    private readonly IWorkContext _workContext;

    public UpdatePrintPaperProfileCommandHandler(IAsyncRepository<PrintPaperProfile> papers, IWorkContext workContext)
    {
        _papers = papers;
        _workContext = workContext;
    }

    public async Task<Unit> Handle(UpdatePrintPaperProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = (await _papers.SearchAsync(p => p.Id == request.Id)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy khổ giấy.");
        if (profile.CompanyId == null)
            throw new UserFriendlyException("Không thể sửa khổ giấy dùng chung.");

        CreatePrintPaperProfileCommandHandler.Validate(profile.Code, request.WidthMm, request.HeightMm, request.Orientation);

        profile.UpdateDetails(request.Name.Trim(), request.WidthMm, request.HeightMm, request.Orientation,
            request.MarginTopMm, request.MarginRightMm, request.MarginBottomMm, request.MarginLeftMm);
        PrintCommandSupport.Touch(profile, PrintCommandSupport.UserId(_workContext));
        await _papers.UpdateAsync(profile);
        return Unit.Value;
    }
}

public class DeletePrintPaperProfileCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
}

public class DeletePrintPaperProfileCommandHandler : IRequestHandler<DeletePrintPaperProfileCommand, Unit>
{
    private readonly IAsyncRepository<PrintPaperProfile> _papers;
    private readonly IAsyncRepository<PrintTemplateAssignment> _assignments;

    public DeletePrintPaperProfileCommandHandler(
        IAsyncRepository<PrintPaperProfile> papers,
        IAsyncRepository<PrintTemplateAssignment> assignments)
    {
        _papers = papers;
        _assignments = assignments;
    }

    public async Task<Unit> Handle(DeletePrintPaperProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = (await _papers.SearchAsync(p => p.Id == request.Id)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy khổ giấy.");
        if (profile.CompanyId == null)
            throw new UserFriendlyException("Không thể xoá khổ giấy dùng chung.");

        if ((await _assignments.SearchAsync(a => a.PaperProfileId == profile.Id)).Count > 0)
            throw new UserFriendlyException("Khổ giấy đang được sử dụng, không thể xoá.");

        await _papers.DeleteAsync(profile);
        return Unit.Value;
    }
}

// ── Assignment ────────────────────────────────────────────────────────────────

public class UpsertPrintTemplateAssignmentCommand : IRequest<Guid>
{
    public Guid? Id { get; set; }
    public Guid TemplateId { get; set; }
    public Guid TemplateVersionId { get; set; }
    public Guid PaperProfileId { get; set; }
    public bool IsDefault { get; set; } = true;
}

public class UpsertPrintTemplateAssignmentCommandHandler : IRequestHandler<UpsertPrintTemplateAssignmentCommand, Guid>
{
    private readonly IAsyncRepository<PrintTemplateAssignment> _assignments;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintPaperProfile> _papers;
    private readonly IWorkContext _workContext;

    public UpsertPrintTemplateAssignmentCommandHandler(
        IAsyncRepository<PrintTemplateAssignment> assignments,
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintPaperProfile> papers,
        IWorkContext workContext)
    {
        _assignments = assignments;
        _versions = versions;
        _templates = templates;
        _papers = papers;
        _workContext = workContext;
    }

    public async Task<Guid> Handle(UpsertPrintTemplateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = PrintCommandSupport.RequireCompany(_workContext);
        var template = (await _templates.SearchAsync(t => t.Id == request.TemplateId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");
        var version = (await _versions.SearchAsync(v => v.Id == request.TemplateVersionId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy version.");
        if (version.TemplateId != template.Id)
            throw new UserFriendlyException("Version không thuộc template.");
        if ((await _papers.SearchAsync(p => p.Id == request.PaperProfileId)).Count == 0)
            throw new UserFriendlyException("Không tìm thấy khổ giấy.");

        var userId = PrintCommandSupport.UserId(_workContext);
        var existing = request.Id.HasValue
            ? (await _assignments.SearchAsync(a => a.Id == request.Id.Value)).FirstOrDefault()
            : null;
        if (existing != null && existing.TemplateId != template.Id)
            throw new UserFriendlyException("Assignment không thuộc template.");

        if (request.IsDefault)
        {
            var otherDefaults = await _assignments.SearchAsync(a => a.TemplateId == template.Id && a.IsDefault);
            foreach (var other in otherDefaults.Where(a => existing == null || a.Id != existing.Id))
            {
                other.IsDefault = false;
                PrintCommandSupport.Touch(other, userId);
                await _assignments.UpdateAsync(other);
            }
        }

        if (existing != null)
        {
            existing.TemplateVersionId = version.Id;
            existing.PaperProfileId = request.PaperProfileId;
            existing.IsDefault = request.IsDefault;
            PrintCommandSupport.Touch(existing, userId);
            await _assignments.UpdateAsync(existing);
            return existing.Id;
        }

        var assignment = new PrintTemplateAssignment
        {
            TemplateId = template.Id,
            TemplateVersionId = version.Id,
            PaperProfileId = request.PaperProfileId,
            IsDefault = request.IsDefault,
            CompanyId = companyId,
            CreatedById = userId,
            UpdateById = userId,
        };
        await _assignments.InsertAsync(assignment);
        return assignment.Id;
    }
}
