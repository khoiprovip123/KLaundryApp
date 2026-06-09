using Application.PermissionGroups.Commands;
using Application.PermissionGroups.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App
{
    [Route("api/app/permission-groups")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    [RequireCompany] // Yêu cầu user phải thuộc về một company (trừ SuperAdmin)
    public class PermissionGroupsController : BaseApiController
    {
        [HttpGet]
        [CheckAccess(Actions = Permissions.Companies_View)]
        public async Task<IActionResult> GetPermissionGroups([FromQuery] GetPagePermissionGroupQuery query)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            var result = await Mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [CheckAccess(Actions = Permissions.Companies_View)]
        public async Task<IActionResult> GetPermissionGroupById(Guid id, [FromQuery] bool includeEmployees = true)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            var result = await Mediator.Send(new GetPermissionGroupByIdQuery { Id = id, IncludeEmployees = includeEmployees });
            return Ok(result);
        }

        [HttpGet("{id}/employees")]
        [CheckAccess(Actions = Permissions.Companies_View)]
        public async Task<IActionResult> GetEmployeesByPermissionGroup(Guid id)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            var result = await Mediator.Send(new GetEmployeesByPermissionGroupQuery { PermissionGroupId = id });
            return Ok(result);
        }

        [UowAttribute]
        [HttpPost]
        [CheckAccess(Actions = Permissions.Companies_Create)]
        public async Task<IActionResult> CreatePermissionGroup([FromBody] CreatePermissionGroupCommand command)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            command.CompanyId = companyId.Value;
            var result = await Mediator.Send(command);
            return Ok(new { id = result });
        }

        [Uow]
        [HttpPut("{id}")]
        [CheckAccess(Actions = Permissions.Companies_Update)]
        public async Task<IActionResult> UpdatePermissionGroup(Guid id, [FromBody] UpdatePermissionGroupCommand command)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            if (id != command.Id) return BadRequest("Id không khớp");
            await Mediator.Send(command);
            return Ok();
        }

        [Uow]
        [HttpDelete("{id}")]
        [CheckAccess(Actions = Permissions.Companies_Delete)]
        public async Task<IActionResult> DeletePermissionGroup(Guid id)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            await Mediator.Send(new DeletePermissionGroupCommand { Id = id });
            return Ok();
        }

        [Uow]
        [HttpPost("{id}/employees")]
        [CheckAccess(Actions = Permissions.Companies_Update)]
        public async Task<IActionResult> AddEmployeesToPermissionGroup(Guid id, [FromBody] AddEmployeesToPermissionGroupCommand command)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            if (id != command.PermissionGroupId) return BadRequest("Id không khớp");
            await Mediator.Send(command);
            return Ok();
        }

        [Uow]
        [HttpDelete("{id}/employees")]
        [CheckAccess(Actions = Permissions.Companies_Update)]
        public async Task<IActionResult> RemoveEmployeesFromPermissionGroup(Guid id, [FromBody] RemoveEmployeesFromPermissionGroupCommand command)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            if (id != command.PermissionGroupId) return BadRequest("Id không khớp");
            await Mediator.Send(command);
            return Ok();
        }
    }
}
