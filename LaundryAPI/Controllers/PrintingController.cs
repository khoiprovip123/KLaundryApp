using System;
using System.Threading.Tasks;
using Application.Printing.Commands;
using Application.Printing.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers;

/// <summary>
/// API module Printing — controller mỏng, mọi logic nằm trong Application handlers.
/// Tenant luôn lấy từ execution context (AppScheme token), không nhận CompanyId từ client.
/// </summary>
[Route("api")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class PrintingController : BaseApiController
{
    // ── Templates ────────────────────────────────────────────────────────────

    [HttpGet("print-templates")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetTemplates([FromQuery] bool? isActive)
        => Ok(await Mediator.Send(new GetPrintTemplatesQuery { IsActive = isActive }));

    [HttpGet("print-templates/{id:guid}")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetTemplate(Guid id)
        => Ok(await Mediator.Send(new GetPrintTemplateDetailQuery { Id = id }));

    [Uow]
    [HttpPost("print-templates")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> CreateTemplate([FromBody] CreatePrintDocumentTemplateCommand command)
        => Ok(new { id = await Mediator.Send(command) });

    [Uow]
    [HttpPut("print-templates/{id:guid}")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] UpdatePrintDocumentTemplateCommand command)
    {
        command.Id = id;
        await Mediator.Send(command);
        return Ok(new { message = "Cập nhật template thành công." });
    }

    // ── Versions ─────────────────────────────────────────────────────────────

    [Uow]
    [HttpPost("print-templates/{id:guid}/versions")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> CreateVersion(Guid id, [FromBody] CreatePrintTemplateVersionCommand command)
    {
        command.TemplateId = id;
        return Ok(new { id = await Mediator.Send(command) });
    }

    [Uow]
    [HttpPut("print-template-versions/{versionId:guid}")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdateVersion(Guid versionId, [FromBody] UpdatePrintTemplateVersionCommand command)
    {
        command.Id = versionId;
        await Mediator.Send(command);
        return Ok(new { message = "Đã lưu nháp." });
    }

    [HttpPost("print-template-versions/{versionId:guid}/validate")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> ValidateVersion(Guid versionId)
        => Ok(await Mediator.Send(new ValidatePrintVersionQuery { VersionId = versionId }));

    [HttpPost("print-template-versions/{versionId:guid}/preview")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> PreviewVersion(
        Guid versionId, [FromQuery] Guid? recordId, [FromQuery] string? paperCode)
        => Ok(await Mediator.Send(new PreviewPrintVersionQuery
        {
            VersionId = versionId,
            RecordId = recordId,
            PaperCode = paperCode,
        }));

    [Uow]
    [HttpPost("print-template-versions/{versionId:guid}/publish")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> PublishVersion(Guid versionId, [FromQuery] Guid? paperProfileId)
    {
        await Mediator.Send(new PublishPrintTemplateVersionCommand
        {
            VersionId = versionId,
            PaperProfileId = paperProfileId,
        });
        return Ok(new { message = "Đã publish template." });
    }

    [Uow]
    [HttpPost("print-template-versions/{versionId:guid}/rollback")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> RollbackVersion(Guid versionId)
        => Ok(new { id = await Mediator.Send(new RollbackPrintTemplateVersionCommand { VersionId = versionId }) });

    // ── Paper profiles ───────────────────────────────────────────────────────

    [HttpGet("print-paper-profiles")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetPaperProfiles()
        => Ok(await Mediator.Send(new GetPrintPaperProfilesQuery()));

    [Uow]
    [HttpPost("print-paper-profiles")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> CreatePaperProfile([FromBody] CreatePrintPaperProfileCommand command)
        => Ok(new { id = await Mediator.Send(command) });

    [Uow]
    [HttpPut("print-paper-profiles/{id:guid}")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdatePaperProfile(Guid id, [FromBody] UpdatePrintPaperProfileCommand command)
    {
        command.Id = id;
        await Mediator.Send(command);
        return Ok(new { message = "Cập nhật khổ giấy thành công." });
    }

    [Uow]
    [HttpDelete("print-paper-profiles/{id:guid}")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> DeletePaperProfile(Guid id)
    {
        await Mediator.Send(new DeletePrintPaperProfileCommand { Id = id });
        return Ok(new { message = "Đã xoá khổ giấy." });
    }

    // ── Assignments ──────────────────────────────────────────────────────────

    [HttpGet("print-template-assignments")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetAssignments([FromQuery] Guid templateId)
        => Ok(await Mediator.Send(new GetPrintAssignmentsQuery { TemplateId = templateId }));

    [Uow]
    [HttpPost("print-template-assignments")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpsertAssignment([FromBody] UpsertPrintTemplateAssignmentCommand command)
        => Ok(new { id = await Mediator.Send(command) });

    [Uow]
    [HttpPut("print-template-assignments/{id:guid}")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdateAssignment(Guid id, [FromBody] UpsertPrintTemplateAssignmentCommand command)
    {
        command.Id = id;
        await Mediator.Send(command);
        return Ok(new { message = "Cập nhật assignment thành công." });
    }

    // ── Document definitions ─────────────────────────────────────────────────

    [HttpGet("print-document-definitions")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetDefinitions()
        => Ok(await Mediator.Send(new GetPrintDocumentDefinitionsQuery()));

    [HttpGet("print-document-definitions/{code}")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetDefinition(string code)
    {
        var all = await Mediator.Send(new GetPrintDocumentDefinitionsQuery());
        var found = all.Find(d => string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase));
        if (found == null)
            throw new KeyNotFoundException("Không tìm thấy định nghĩa tài liệu.");
        return Ok(found);
    }

    // ── Render ───────────────────────────────────────────────────────────────

    [HttpPost("print/render")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> Render([FromBody] RenderPrintQuery query)
        => Ok(await Mediator.Send(query));
}
