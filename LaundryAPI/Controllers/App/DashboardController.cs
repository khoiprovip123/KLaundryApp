using Application.Dashboard.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using LHK.Share.Exceptions;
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
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Enforce CompanyId filter
        query.CompanyId = companyId;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("[action]")]
    public async Task<IActionResult> GetCountOrdersToday([FromQuery] GetCountOrdersTodayByStatusQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Enforce CompanyId filter
        query.CompanyId = companyId;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("[action]")]
    public async Task<IActionResult> GetRevenueForTheDay([FromQuery] GetRevenueForTheDayQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Enforce CompanyId filter
        query.CompanyId = companyId;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

}
