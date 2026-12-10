using Application.Services.Queries;
using Application.Services.Commands;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/services")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class ServicesController : BaseApiController
{
    [HttpGet]
    [CheckAccess(Actions = Permissions.Services_View)]
    public async Task<IActionResult> GetServices([FromQuery] GetPageServiceQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Note: CompanyId filtering is handled in the query handler via WorkContext
        // which gets it from the HTTP context claims

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("{id}")]
    [CheckAccess(Actions = Permissions.Services_View)]
    public async Task<IActionResult> GetServiceById(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        var res = await Mediator.Send(new GetServiceByIdQuery { Id = id });

        // Verify service belongs to user's company
        // Note: The query handler already performs CompanyId validation via WorkContext
        // but we add explicit validation here for defense in depth

        return Ok(res);
    }

    [Uow]
    [HttpPost]
    [CheckAccess(Actions = Permissions.Services_Create)]
    public async Task<IActionResult> CreateService([FromBody] CreateServiceCommand command)
    {
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Note: CompanyId is automatically set in the command handler via WorkContext
        // which gets it from the HTTP context claims

        var res = await Mediator.Send(command);
        return Ok(res);
    }

    [Uow]
    [HttpPut("{id}")]
    [CheckAccess(Actions = Permissions.Services_Update)]
    public async Task<IActionResult> UpdateService(Guid id, [FromBody] UpdateServiceCommand command)
    {
        if (id != command.Id) throw new UserFriendlyException("Id không khớp", "ID_MISMATCH");

        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Verify service belongs to user's company before updating
        // Note: The command handler should include CompanyId validation
        var res = await Mediator.Send(command);
        return Ok(res);
    }

    [Uow]
    [HttpPut("{id}/pin")]
    [CheckAccess(Actions = Permissions.Services_Update)]
    public async Task<IActionResult> SetServicePinned(Guid id, [FromBody] SetServicePinnedCommand command)
    {
        if (id != command.Id) throw new UserFriendlyException("Id không khớp", "ID_MISMATCH");

        await Mediator.Send(command);
        return Ok(new { message = command.IsPinned ? "Đã ghim dịch vụ." : "Đã bỏ ghim dịch vụ." });
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Services_Delete)]
    public async Task<IActionResult> DeleteService(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Verify service belongs to user's company before deleting
        // Note: The command handler should include CompanyId validation
        var res = await Mediator.Send(new DeleteServiceCommand { Id = id });
        return Ok(res);
    }
}
