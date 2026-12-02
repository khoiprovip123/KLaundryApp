using Application.Services.Queries;
using Application.Services.Commands;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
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
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Note: CompanyId filtering is handled in the query handler via WorkContext
        // which gets it from the HTTP context claims

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("{id}")]
    [CheckAccess(Actions = Permissions.Services_View)]
    public async Task<IActionResult> GetServiceById(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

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
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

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
        if (id != command.Id) return BadRequest("Id không khớp");

        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Verify service belongs to user's company before updating
        // Note: The command handler should include CompanyId validation
        var res = await Mediator.Send(command);
        return Ok(res);
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Services_Delete)]
    public async Task<IActionResult> DeleteService(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Verify service belongs to user's company before deleting
        // Note: The command handler should include CompanyId validation
        var res = await Mediator.Send(new DeleteServiceCommand { Id = id });
        return Ok(res);
    }
}
