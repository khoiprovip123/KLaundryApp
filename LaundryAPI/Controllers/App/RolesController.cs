using Application.DTOs;
using Application.Roles.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using LHK.Share.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App
{
    [Route("api/app/roles")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class RolesController : BaseApiController
    {
        [HttpGet("permissions")]
        public async Task<IActionResult> GetAllPermissions()
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            var result = await Mediator.Send(new GetAllPermissionsQuery());
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllRoles()
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            var result = await Mediator.Send(new GetAllRolesQuery());
            return Ok(result);
        }

        [HttpGet("{roleName}/permissions")]
        public async Task<IActionResult> GetRolePermissions(string roleName)
        {
            var companyId = User.GetCompanyIdAsGuidOrThrow();

            var roles = await Mediator.Send(new GetAllRolesQuery());
            var role = roles.FirstOrDefault(r => r.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase));

            if (role == null)
                throw new KeyNotFoundException($"Role '{roleName}' không tồn tại");

            return Ok(role.Permissions);
        }
    }
}
