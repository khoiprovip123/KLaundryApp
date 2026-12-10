using Application.Employees.Commands;
using Application.Employees.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using LHK.Share.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App
{
    [Route("api/app/employees")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    [RequireCompany] // Yêu cầu user phải thuộc về một company (trừ SuperAdmin)
    public class EmployeesController : BaseApiController
    {
        [HttpGet]
        [CheckAccess(Actions = Permissions.Companies_View)]
        public async Task<IActionResult> GetEmployees([FromQuery] GetPageEmployeeQuery query)
        {
            // Enforce CompanyId filter from JWT
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            var result = await Mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [CheckAccess(Actions = Permissions.Companies_View)]
        public async Task<IActionResult> GetEmployeeById(string id)
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            var result = await Mediator.Send(new GetEmployeeByIdQuery { Id = id });
            return Ok(result);
        }

        [UowAttribute]
        [HttpPost]
        [CheckAccess(Actions = Permissions.Companies_Create)]
        public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeCommand command)
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            // Enforce CompanyId in command
            command.CompanyId = companyId;

            var result = await Mediator.Send(command);
            return Ok(new { id = result });
        }

        [Uow]
        [HttpPut("{id}")]
        [CheckAccess(Actions = Permissions.Companies_Update)]
        public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeCommand command)
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            if (id != command.Id) throw new UserFriendlyException("Id không khớp", "ID_MISMATCH");
            await Mediator.Send(command);
            return Ok();
        }

        [Uow]
        [HttpDelete("{id}")]
        [CheckAccess(Actions = Permissions.Companies_Delete)]
        public async Task<IActionResult> DeleteEmployee(Guid id)
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            await Mediator.Send(new DeleteEmployeeCommand { Id = id });
            return Ok();
        }
    }
}
