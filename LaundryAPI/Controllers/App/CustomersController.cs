using Application.Partners.Queries;
using Application.Partners.Commands;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/customers")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class CustomersController : BaseApiController
{
    [HttpGet]
    [CheckAccess(Actions = Permissions.Partners_View)]
    public async Task<IActionResult> GetCustomers([FromQuery] GetPagePartnerQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Note: The GetPagePartnerQueryHandler uses WorkContext.CompanyId for filtering,
        // which is automatically populated from JWT claims via CurrentUser

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("{id}")]
    [CheckAccess(Actions = Permissions.Partners_View)]
    public async Task<IActionResult> GetCustomerById(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        var res = await Mediator.Send(new GetPartnerByIdQuery { Id = id });

        // Note: GetPartnerByIdQueryHandler already validates CompanyId via WorkContext
        // and throws UnauthorizedAccessException if access is denied

        return Ok(res);
    }

    [Uow]
    [HttpPost]
    [CheckAccess(Actions = Permissions.Partners_Create)]
    public async Task<IActionResult> CreateCustomer([FromBody] CreatePartnerCommand command)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Note: CreatePartnerCommandHandler uses WorkContext.CompanyId to set CompanyId
        // which is automatically populated from JWT claims via CurrentUser

        var res = await Mediator.Send(command);
        return Ok(res);
    }

    [Uow]
    [HttpPut("{id}")]
    [CheckAccess(Actions = Permissions.Partners_Update)]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] UpdatePartnerCommand command)
    {
        if (id != command.Id) return BadRequest("Id không khớp");

        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Tenant an toàn bởi UpdatePartnerCommandHandler (WorkContext) + write guard.
        var res = await Mediator.Send(command);
        return Ok(res);
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Partners_Delete)]
    public async Task<IActionResult> DeleteCustomer(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Tenant an toàn bởi DeletePartnerCommandHandler (WorkContext) + write guard.
        var res = await Mediator.Send(new DeletePartnerCommand { Id = id });
        return Ok(res);
    }
}
