using Application.Dashboard.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/dashboard")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class DashboardController : BaseApiController
{
    [HttpGet("stats")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetDashboardStats([FromQuery] GetDashboardStatsQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId filter
        query.CompanyId = companyId.Value;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("[action]")]
    public async Task<IActionResult> GetCountOrdersToday([FromQuery] GetCountOrdersTodayByStatusQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId filter
        query.CompanyId = companyId.Value;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("[action]")]
    public async Task<IActionResult> GetRevenueForTheDay([FromQuery] GetRevenueForTheDayQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId filter
        query.CompanyId = companyId.Value;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

}
