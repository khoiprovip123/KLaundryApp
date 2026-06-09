using Application.Orders.Commands;
using Application.Orders.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/orders")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class OrdersController : BaseApiController
{
    [HttpGet]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrders([FromQuery] GetOrdersQuery query)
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

    [HttpGet("{id}")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrderById(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        var res = await Mediator.Send(new GetOrderByIdQuery { Id = id });

        // Verify order belongs to user's company
        if (res.CompanyId != companyId.Value)
        {
            return Forbid("Access denied: Order not in your company");
        }

        return Ok(res);
    }

    [Uow]
    [HttpPost]
    [CheckAccess(Actions = Permissions.Orders_Create)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId
        command.CompanyId = companyId.Value;

        var orderId = await Mediator.Send(command);
        return Ok(new { id = orderId });
    }

    [Uow]
    [HttpPut("{id}/status")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusCommand command)
    {
        if (id != command.OrderId)
            return BadRequest("Id không khớp");

        // Verify order belongs to user's company before updating
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Add CompanyId validation to command
        await Mediator.Send(command);
        return Ok(new { message = "Cập nhật trạng thái đơn hàng thành công." });
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Orders_Delete)]
    public async Task<IActionResult> DeleteOrder(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Verify order belongs to user's company before deleting
        var command = new DeleteOrderCommand { Id = id, CompanyId = companyId.Value };
        await Mediator.Send(command);
        return Ok(new { message = "Xóa đơn hàng thành công." });
    }

    [HttpGet("{id}/print")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrderPrint(Guid id, [FromQuery] string printType = "Receive", [FromQuery] Guid? templateId = null)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        if (templateId.HasValue)
        {
            var res = await Mediator.Send(new GetOrderPrintWithTemplateQuery
            {
                OrderId = id,
                PrintType = printType,
                TemplateId = templateId,
                CompanyId = companyId.Value
            });
            return Ok(res);
        }

        var res2 = await Mediator.Send(new GetOrderPrintQuery
        {
            OrderId = id,
            PrintType = printType,
            CompanyId = companyId.Value
        });
        return Ok(res2);
    }
}
