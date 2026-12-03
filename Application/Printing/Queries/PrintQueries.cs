using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Printing.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Printing.Queries;

// ── Templates ─────────────────────────────────────────────────────────────────

public class GetPrintTemplatesQuery : IRequest<List<PrintTemplateListItemDto>>
{
    public bool? IsActive { get; set; }
}

public class GetPrintTemplatesQueryHandler : IRequestHandler<GetPrintTemplatesQuery, List<PrintTemplateListItemDto>>
{
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;

    public GetPrintTemplatesQueryHandler(
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintDocumentTemplateVersion> versions)
    {
        _templates = templates;
        _versions = versions;
    }

    public async Task<List<PrintTemplateListItemDto>> Handle(GetPrintTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = await _templates.SearchAsync(
            request.IsActive.HasValue ? t => t.IsActive == request.IsActive.Value : null);

        var published = (await _versions.SearchAsync(v => v.Status == PrintConstants.VersionStatus.Published))
            .GroupBy(v => v.TemplateId)
            .ToDictionary(g => g.Key, g => g.Max(v => v.Version));

        return templates
            .OrderBy(t => t.Name)
            .Select(t => new PrintTemplateListItemDto
            {
                Id = t.Id,
                Code = t.Code,
                Name = t.Name,
                Description = t.Description,
                IsActive = t.IsActive,
                PublishedVersion = published.TryGetValue(t.Id, out var v) ? v : null,
                LastModified = t.LastUpdated,
                LastModifiedBy = t.UpdateById,
                IsGlobal = t.CompanyId == null,
            })
            .ToList();
    }
}

public class GetPrintTemplateDetailQuery : IRequest<PrintTemplateDetailDto>
{
    public Guid Id { get; set; }
}

public class GetPrintTemplateDetailQueryHandler : IRequestHandler<GetPrintTemplateDetailQuery, PrintTemplateDetailDto>
{
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;

    public GetPrintTemplateDetailQueryHandler(
        IAsyncRepository<PrintDocumentTemplate> templates,
        IAsyncRepository<PrintDocumentTemplateVersion> versions)
    {
        _templates = templates;
        _versions = versions;
    }

    public async Task<PrintTemplateDetailDto> Handle(GetPrintTemplateDetailQuery request, CancellationToken cancellationToken)
    {
        var template = (await _templates.SearchAsync(t => t.Id == request.Id)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var versions = await _versions.SearchAsync(v => v.TemplateId == template.Id);

        return new PrintTemplateDetailDto
        {
            Id = template.Id,
            Code = template.Code,
            Name = template.Name,
            Description = template.Description,
            IsActive = template.IsActive,
            IsGlobal = template.CompanyId == null,
            Versions = versions
                .OrderByDescending(v => v.Version)
                .Select(v => new PrintTemplateVersionDto
                {
                    Id = v.Id,
                    Version = v.Version,
                    Content = v.Content,
                    CssContent = v.CssContent,
                    Status = v.Status,
                    PublishedTime = v.PublishedTime,
                    PublishedBy = v.PublishedBy,
                    DateCreated = v.DateCreated,
                    CreatedBy = v.CreatedById,
                    CompanyId = v.CompanyId,
                })
                .ToList(),
        };
    }
}

// ── Document definitions ──────────────────────────────────────────────────────

public class GetPrintDocumentDefinitionsQuery : IRequest<List<PrintDocumentDefinitionDto>>
{
}

public class GetPrintDocumentDefinitionsQueryHandler : IRequestHandler<GetPrintDocumentDefinitionsQuery, List<PrintDocumentDefinitionDto>>
{
    private readonly IPrintDocumentRegistry _registry;

    public GetPrintDocumentDefinitionsQueryHandler(IPrintDocumentRegistry registry) => _registry = registry;

    public Task<List<PrintDocumentDefinitionDto>> Handle(GetPrintDocumentDefinitionsQuery request, CancellationToken cancellationToken)
    {
        var result = _registry.All()
            .Select(d => new PrintDocumentDefinitionDto
            {
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                ModelType = d.ModelType.Name,
                SupportedPaperCodes = d.SupportedPaperCodes.ToList(),
                Fields = d.Fields.Select(f => new PrintFieldDto
                {
                    Path = f.Path,
                    Label = f.Label,
                    DataType = f.DataType,
                    Description = f.Description,
                }).ToList(),
            })
            .ToList();

        return Task.FromResult(result);
    }
}

// ── Paper profiles ────────────────────────────────────────────────────────────

public class GetPrintPaperProfilesQuery : IRequest<List<PrintPaperProfileDto>>
{
}

public class GetPrintPaperProfilesQueryHandler : IRequestHandler<GetPrintPaperProfilesQuery, List<PrintPaperProfileDto>>
{
    private readonly IAsyncRepository<PrintPaperProfile> _profiles;

    public GetPrintPaperProfilesQueryHandler(IAsyncRepository<PrintPaperProfile> profiles) => _profiles = profiles;

    public async Task<List<PrintPaperProfileDto>> Handle(GetPrintPaperProfilesQuery request, CancellationToken cancellationToken)
    {
        var profiles = await _profiles.SearchAsync();
        return profiles
            .OrderBy(p => p.WidthMm)
            .Select(ToDto)
            .ToList();
    }

    internal static PrintPaperProfileDto ToDto(PrintPaperProfile p) => new()
    {
        Id = p.Id,
        Code = p.Code,
        Name = p.Name,
        WidthMm = p.WidthMm,
        HeightMm = p.HeightMm,
        Orientation = p.Orientation,
        MarginTopMm = p.MarginTopMm,
        MarginRightMm = p.MarginRightMm,
        MarginBottomMm = p.MarginBottomMm,
        MarginLeftMm = p.MarginLeftMm,
        CompanyId = p.CompanyId,
    };
}

// ── Assignments ───────────────────────────────────────────────────────────────

public class GetPrintAssignmentsQuery : IRequest<List<PrintTemplateAssignmentDto>>
{
    public Guid TemplateId { get; set; }
}

public class GetPrintAssignmentsQueryHandler : IRequestHandler<GetPrintAssignmentsQuery, List<PrintTemplateAssignmentDto>>
{
    private readonly IAsyncRepository<PrintTemplateAssignment> _assignments;
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IAsyncRepository<PrintPaperProfile> _papers;

    public GetPrintAssignmentsQueryHandler(
        IAsyncRepository<PrintTemplateAssignment> assignments,
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IAsyncRepository<PrintPaperProfile> papers)
    {
        _assignments = assignments;
        _versions = versions;
        _papers = papers;
    }

    public async Task<List<PrintTemplateAssignmentDto>> Handle(GetPrintAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _assignments.SearchAsync(a => a.TemplateId == request.TemplateId);
        if (assignments.Count == 0)
            return new List<PrintTemplateAssignmentDto>();

        // Lọc trong bộ nhớ để không phụ thuộc khả năng dịch Contains của EF cho tập id động.
        var versionIds = assignments.Select(a => a.TemplateVersionId).ToHashSet();
        var paperIds = assignments.Select(a => a.PaperProfileId).ToHashSet();
        var versions = (await _versions.SearchAsync())
            .Where(v => versionIds.Contains(v.Id))
            .ToDictionary(v => v.Id, v => v.Version);
        var papers = (await _papers.SearchAsync())
            .Where(p => paperIds.Contains(p.Id))
            .ToDictionary(p => p.Id, p => p.Code);

        return assignments
            .Select(a => new PrintTemplateAssignmentDto
            {
                Id = a.Id,
                TemplateId = a.TemplateId,
                TemplateVersionId = a.TemplateVersionId,
                TemplateVersion = versions.TryGetValue(a.TemplateVersionId, out var v) ? v : 0,
                PaperProfileId = a.PaperProfileId,
                PaperProfileCode = papers.TryGetValue(a.PaperProfileId, out var c) ? c : string.Empty,
                IsDefault = a.IsDefault,
            })
            .ToList();
    }
}

// ── Render / Preview / Validate ───────────────────────────────────────────────

public class RenderPrintQuery : IRequest<PrintRenderResultDto>
{
    public string TemplateCode { get; set; } = string.Empty;
    public Guid? RecordId { get; set; }
    public string? PaperCode { get; set; }
    public string? PrintType { get; set; }
}

public class RenderPrintQueryHandler : IRequestHandler<RenderPrintQuery, PrintRenderResultDto>
{
    private readonly IPrintRenderer _renderer;

    public RenderPrintQueryHandler(IPrintRenderer renderer) => _renderer = renderer;

    public async Task<PrintRenderResultDto> Handle(RenderPrintQuery request, CancellationToken cancellationToken)
    {
        var result = await _renderer.RenderAsync(new PrintRenderRequest
        {
            TemplateCode = request.TemplateCode,
            RecordId = request.RecordId,
            PaperCode = request.PaperCode,
            Variant = request.PrintType,
        }, cancellationToken);

        return new PrintRenderResultDto
        {
            Html = result.Html,
            TemplateCode = result.TemplateCode,
            TemplateVersion = result.TemplateVersion,
            PaperProfileCode = result.PaperProfileCode,
        };
    }
}

public class PreviewPrintVersionQuery : IRequest<PrintRenderResultDto>
{
    public Guid VersionId { get; set; }
    public Guid? RecordId { get; set; }
    public string? PaperCode { get; set; }
}

public class PreviewPrintVersionQueryHandler : IRequestHandler<PreviewPrintVersionQuery, PrintRenderResultDto>
{
    private readonly IPrintRenderer _renderer;

    public PreviewPrintVersionQueryHandler(IPrintRenderer renderer) => _renderer = renderer;

    public async Task<PrintRenderResultDto> Handle(PreviewPrintVersionQuery request, CancellationToken cancellationToken)
    {
        var result = await _renderer.RenderVersionAsync(request.VersionId, request.RecordId, request.PaperCode, cancellationToken);
        return new PrintRenderResultDto
        {
            Html = result.Html,
            TemplateCode = result.TemplateCode,
            TemplateVersion = result.TemplateVersion,
            PaperProfileCode = result.PaperProfileCode,
        };
    }
}

public class ValidatePrintVersionQuery : IRequest<PrintValidationResult>
{
    public Guid VersionId { get; set; }
}

public class ValidatePrintVersionQueryHandler : IRequestHandler<ValidatePrintVersionQuery, PrintValidationResult>
{
    private readonly IAsyncRepository<PrintDocumentTemplateVersion> _versions;
    private readonly IAsyncRepository<PrintDocumentTemplate> _templates;
    private readonly IPrintDocumentRegistry _registry;
    private readonly IPrintTemplateValidator _validator;

    public ValidatePrintVersionQueryHandler(
        IAsyncRepository<PrintDocumentTemplateVersion> versions,
        IAsyncRepository<PrintDocumentTemplate> templates,
        IPrintDocumentRegistry registry,
        IPrintTemplateValidator validator)
    {
        _versions = versions;
        _templates = templates;
        _registry = registry;
        _validator = validator;
    }

    public async Task<PrintValidationResult> Handle(ValidatePrintVersionQuery request, CancellationToken cancellationToken)
    {
        var version = (await _versions.SearchAsync(v => v.Id == request.VersionId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy version.");
        var template = (await _templates.SearchAsync(t => t.Id == version.TemplateId)).FirstOrDefault()
            ?? throw new UserFriendlyException("Không tìm thấy template.");

        var definition = _registry.Find(template.Code)
            ?? throw new UserFriendlyException($"Chưa có định nghĩa tài liệu cho code '{template.Code}'.");

        return _validator.Validate(version.Content, definition);
    }
}
