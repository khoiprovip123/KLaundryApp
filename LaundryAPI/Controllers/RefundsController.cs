using Application.Refunds.Commands;
using Application.Refunds.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class RefundsController : BaseApiController
    {
        [HttpGet]
        [CheckAccess(Actions = Permissions.Refunds_View)]
        public async Task<IActionResult> GetRefunds([FromQuery] GetRefundsQuery query)
        {
            var res = await Mediator.Send(query);
            return Ok(res);
        }

        [HttpGet("{id}")]
        [CheckAccess(Actions = Permissions.Refunds_View)]
        public async Task<IActionResult> GetRefundById(Guid id)
        {
            var res = await Mediator.Send(new GetRefundByIdQuery { Id = id });
            return Ok(res);
        }

        [Uow]
        [HttpPost]
        [CheckAccess(Actions = Permissions.Refunds_Create)]
        public async Task<IActionResult> CreateRefund([FromBody] CreateRefundCommand command)
        {
            var refundId = await Mediator.Send(command);
            return Ok(new { id = refundId });
        }

        [Uow]
        [HttpPost("{id}/cancel")]
        [CheckAccess(Actions = Permissions.Refunds_Cancel)]
        public async Task<IActionResult> CancelRefund(Guid id, [FromBody] CancelRefundCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Hủy hoàn tiền thành công." });
        }
    }
}
