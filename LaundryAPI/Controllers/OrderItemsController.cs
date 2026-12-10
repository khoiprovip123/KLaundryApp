 using Application.Orders.Commands;
using Domain.Constants;
using LaundryAPI.Attributes;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class OrderItemsController : BaseApiController
    {
        [Uow]
        [HttpPut("{orderItemId}")]
        [CheckAccess(Actions = Permissions.Orders_Update)]
        public async Task<IActionResult> UpdateOrderItem(Guid orderItemId, [FromBody] UpdateOrderItemCommand command)
        {
            if (orderItemId != command.OrderItemId)
                throw new UserFriendlyException("Id không khớp", "ID_MISMATCH");

            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật chi tiết dịch vụ thành công." });
        }
    }
}

