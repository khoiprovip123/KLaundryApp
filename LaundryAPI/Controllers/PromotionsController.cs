using Application.Promotions.Commands;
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
    public class PromotionsController : BaseApiController
    {
        [HttpGet]
        [CheckAccess(Actions = Permissions.Promotions_View)]
        public async Task<IActionResult> GetPromotions([FromQuery] GetPromotionsQuery query)
            => Ok(await Mediator.Send(query));

        [HttpGet("{id}")]
        [CheckAccess(Actions = Permissions.Promotions_View)]
        public async Task<IActionResult> GetPromotionById(Guid id)
            => Ok(await Mediator.Send(new GetPromotionByIdQuery { Id = id }));

        [Uow]
        [HttpPost]
        [CheckAccess(Actions = Permissions.Promotions_Create)]
        public async Task<IActionResult> CreatePromotion([FromBody] CreatePromotionCommand command)
            => Ok(new { id = await Mediator.Send(command) });

        [Uow]
        [HttpPut("{id}")]
        [CheckAccess(Actions = Permissions.Promotions_Update)]
        public async Task<IActionResult> UpdatePromotion(Guid id, [FromBody] UpdatePromotionCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật chương trình thành công." });
        }

        [Uow]
        [HttpPost("{id}/activate")]
        [CheckAccess(Actions = Permissions.Promotions_Update)]
        public async Task<IActionResult> Activate(Guid id)
        {
            await Mediator.Send(new ActivatePromotionCommand { Id = id });
            return Ok(new { message = "Kích hoạt chương trình thành công." });
        }

        [Uow]
        [HttpPost("{id}/pause")]
        [CheckAccess(Actions = Permissions.Promotions_Update)]
        public async Task<IActionResult> Pause(Guid id)
        {
            await Mediator.Send(new PausePromotionCommand { Id = id });
            return Ok(new { message = "Tạm dừng chương trình thành công." });
        }

        [Uow]
        [HttpDelete("{id}")]
        [CheckAccess(Actions = Permissions.Promotions_Delete)]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Mediator.Send(new DeletePromotionCommand { Id = id });
            return Ok(new { message = "Xóa chương trình thành công." });
        }

        // ─── Reward / voucher của khách ───
        [HttpGet("customers/{partnerId}/rewards/available")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetAvailableRewards(Guid partnerId)
            => Ok(await Mediator.Send(new GetAvailableRewardsQuery { PartnerId = partnerId }));

        [HttpGet("customers/{partnerId}/rewards")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetCustomerRewards(Guid partnerId)
            => Ok(await Mediator.Send(new GetCustomerRewardsQuery { PartnerId = partnerId }));

        [HttpGet("customers/{partnerId}/progress")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetCustomerProgress(Guid partnerId)
            => Ok(await Mediator.Send(new GetCustomerProgressQuery { PartnerId = partnerId }));

        [HttpGet("{id}/customers-progress")]
        [CheckAccess(Actions = Permissions.Promotions_View)]
        public async Task<IActionResult> GetPromotionCustomerProgress(Guid id)
            => Ok(await Mediator.Send(new GetPromotionCustomerProgressQuery { PromotionId = id }));

        [HttpGet("redemptions")]
        [CheckAccess(Actions = Permissions.Loyalty_View)]
        public async Task<IActionResult> GetRedemptions([FromQuery] GetRedemptionsQuery query)
            => Ok(await Mediator.Send(query));
    }
}
