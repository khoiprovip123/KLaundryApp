using Application.Loyalty.Commands;
using Application.Promotions.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class LoyaltyController : BaseApiController
    {
        [HttpGet("program")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetProgram()
            => Ok(await Mediator.Send(new GetLoyaltyProgramQuery()));

        [Uow]
        [HttpPost("program")]
        [CheckAccess(Actions = Permissions.Loyalty_Adjust)]
        public async Task<IActionResult> UpdateProgram([FromBody] UpdateLoyaltyProgramCommand command)
            => Ok(new { id = await Mediator.Send(command) });

        [HttpGet("customers/{partnerId}")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetCustomerLoyalty(Guid partnerId)
            => Ok(await Mediator.Send(new GetCustomerLoyaltyQuery { PartnerId = partnerId }));

        [HttpGet("customers/{partnerId}/transactions")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetTransactions(Guid partnerId, [FromQuery] GetLoyaltyTransactionsQuery query)
        {
            query.PartnerId = partnerId;
            return Ok(await Mediator.Send(query));
        }

        /// <summary>Điều chỉnh thủ công điểm/lượt — quyền riêng, lý do bắt buộc, ghi ledger.</summary>
        [Uow]
        [HttpPost("customers/{partnerId}/adjust")]
        [CheckAccess(Actions = Permissions.Loyalty_Adjust)]
        public async Task<IActionResult> Adjust(Guid partnerId, [FromBody] AdjustLoyaltyCommand command)
        {
            command.PartnerId = partnerId;
            await Mediator.Send(command);
            return Ok(new { message = "Điều chỉnh tích lũy thành công." });
        }

        /// <summary>Đổi điểm lấy voucher giảm tiền.</summary>
        [Uow]
        [HttpPost("customers/{partnerId}/redeem-points")]
        [CheckAccess(Actions = Permissions.Rewards_Redeem)]
        public async Task<IActionResult> RedeemPoints(Guid partnerId, [FromBody] RedeemPointsCommand command)
        {
            command.PartnerId = partnerId;
            var rewardId = await Mediator.Send(command);
            return Ok(new { id = rewardId });
        }
    }
}
