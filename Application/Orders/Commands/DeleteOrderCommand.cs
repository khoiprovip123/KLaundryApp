using Domain.Constants;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Orders.Commands
{
    public class DeleteOrderCommand : IRequest<Unit>
    {
        // Giữ cho API contract; cách ly tenant do global query filter, không dùng giá trị này.
        public Guid CompanyId { get; set; }
        public Guid Id { get; set; }
    }

    public class DeleteOrderCommandHandler : IRequestHandler<DeleteOrderCommand, Unit>
    {
        private readonly IOrderService _orderService;
        private readonly Loyalty.OrderLoyaltyService _loyaltyService;
        private readonly Promotions.OrderPromotionService _promotionService;

        public DeleteOrderCommandHandler(
            IOrderService orderService,
            Loyalty.OrderLoyaltyService loyaltyService,
            Promotions.OrderPromotionService promotionService)
        {
            _orderService = orderService;
            _loyaltyService = loyaltyService;
            _promotionService = promotionService;
        }

        public async Task<Unit> Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
        {
            // Lấy đơn hàng
            var order = await _orderService.GetWithDetailsAsync(request.Id, cancellationToken);
            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Kiểm tra trạng thái thanh toán - chỉ cho phép xóa nếu chưa thanh toán
            if (order.PaymentStatus != null &&
                (order.PaymentStatus.Equals(PaymentStatus.Paid, StringComparison.OrdinalIgnoreCase) ||
                 order.PaymentStatus.Equals("Đã thanh toán", StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException("Không thể xóa đơn hàng đã thanh toán.", "ORDER_ALREADY_PAID");
            }

            // Đơn đã phát sinh giao dịch tài chính (thu/hoàn) → không xóa vật lý.
            if (order.PaidAmount != 0 || order.RefundedAmount != 0)
            {
                throw new UserFriendlyException(
                    "Đơn đã có giao dịch thu/hoàn tiền — không thể xóa. Hủy các payment/refund liên quan trước.", "ORDER_HAS_FINANCIAL_HISTORY");
            }

            // Đảo loyalty (lượt/điểm đã cộng) + đảo promotion usage + thu hồi reward chưa dùng trước khi xóa.
            await _loyaltyService.ReverseOrderAsync(order);
            await _promotionService.ReverseOrderAsync(order);

            // Xóa đơn hàng
            await _orderService.DeleteAsync(order);

            return Unit.Value;
        }
    }
}

