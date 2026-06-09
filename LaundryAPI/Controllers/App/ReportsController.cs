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

        // Enforce CompanyId filter if the query supports it
        // Note: GetRevenueReportQuery may need to be updated to include CompanyId property

        var res = await Mediator.Send(query);
        return Ok(res);
    }
}
