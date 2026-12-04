using Application.Reports.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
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
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId filter (handler phải lọc theo CompanyId này)
        query.CompanyId = companyId.Value;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("cashflow")]
    [CheckAccess(Actions = Permissions.Finance_View)]
    public async Task<IActionResult> GetDailyCashflow([FromQuery] GetDailyCashflowQuery query)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        query.CompanyId = companyId.Value;

        return Ok(await Mediator.Send(query));
    }
}
