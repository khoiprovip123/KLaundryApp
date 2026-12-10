using Application.Reports.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/reports")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class ReportsController : BaseApiController
{
    [HttpGet("revenue")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetRevenueReport([FromQuery] GetRevenueReportQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        // Enforce CompanyId filter (handler phải lọc theo CompanyId này)
        query.CompanyId = companyId;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("cashflow")]
    [CheckAccess(Actions = Permissions.Finance_View)]
    public async Task<IActionResult> GetDailyCashflow([FromQuery] GetDailyCashflowQuery query)
    {
        var companyId = User.GetCompanyIdAsGuidOrThrow();

        query.CompanyId = companyId;

        return Ok(await Mediator.Send(query));
    }
}
