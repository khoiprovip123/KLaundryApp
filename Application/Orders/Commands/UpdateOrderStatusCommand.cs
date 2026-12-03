using Domain.Constants;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Orders.Commands
{
    public class UpdateOrderStatusCommand : IRequest<Unit>
    {
        public Guid OrderId { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, Unit>
    {
        private readonly IOrderService _orderService;
        private readonly Loyalty.OrderLoyaltyService _loyaltyService;
        private readonly Promotions.OrderPromotionService _promotionService;

        public UpdateOrderStatusCommandHandler(
            IOrderService orderService,
            Loyalty.OrderLoyaltyService loyaltyService,
            Promotions.OrderPromotionService promotionService)
        {
            _orderService = orderService;
            _loyaltyService = loyaltyService;
            _promotionService = promotionService;
        }

        public async Task<Unit> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
        {
            // Validate trạng thái
            if (!OrderStatus.IsValid(request.Status))
            {
                throw new UserFriendlyException(
                    $"Trạng thái không hợp lệ. Các trạng thái hợp lệ: {string.Join(", ", OrderStatus.GetAll())}",
                    "INVALID_STATUS");
            }

            // Lấy Order
            var order = await _orderService.GetWithDetailsAsync(request.OrderId, cancellationToken);
            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Validate chuyển đổi trạng thái hợp lệ
            ValidateStatusTransition(request.Status);

            var wasDelivered = order.Status == OrderStatus.Delivered;

            // Cập nhật trạng thái
            order.ChangeStatus(request.Status, DateTime.UtcNow, OrderStatus.Received);

            await _orderService.UpdateAsync(order);

            // Đơn hoàn thành (Delivered): cộng loyalty (idempotent) + đánh giá milestone promotions.
            if (!wasDelivered && request.Status == OrderStatus.Delivered)
            {
                await _loyaltyService.AwardOrderAsync(order);
                await _promotionService.EvaluateMilestonesAsync(order);
            }

            return Unit.Value;
        }

        private void ValidateStatusTransition(string newStatus)
        {
            // Cho phép chuyển từ null hoặc bất kỳ trạng thái nào sang Received (nếu cần reset)
            if (newStatus == OrderStatus.Received)
                return;
        }
    }
}

