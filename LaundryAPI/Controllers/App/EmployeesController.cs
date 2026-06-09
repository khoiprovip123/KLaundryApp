using Application.Employees.Commands;
using Application.Employees.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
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
        public async Task<IActionResult> GetEmployeeById(string id)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            var result = await Mediator.Send(new GetEmployeeByIdQuery { Id = id });
            return Ok(result);
        }

        [UowAttribute]
        [HttpPost]
        [CheckAccess(Actions = Permissions.Companies_Create)]
        public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeCommand command)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            // Enforce CompanyId in command
            command.CompanyId = companyId.Value;

            var result = await Mediator.Send(command);
            return Ok(new { id = result });
        }

        [Uow]
        [HttpPut("{id}")]
        [CheckAccess(Actions = Permissions.Companies_Update)]
        public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeCommand command)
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
        public async Task<IActionResult> DeleteEmployee(Guid id)
        {
            var companyId = User.GetCompanyIdAsGuid();
            if (companyId == null)
            {
                return BadRequest("Invalid token: missing companyId");
            }

            await Mediator.Send(new DeleteEmployeeCommand { Id = id });
            return Ok();
        }
    }
}
