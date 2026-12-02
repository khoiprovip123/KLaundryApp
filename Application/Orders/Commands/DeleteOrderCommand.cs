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

        public DeleteOrderCommandHandler(
            IOrderService orderService)
        {
            _orderService = orderService;
        }

        public async Task<Unit> Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
        {
            // Lấy đơn hàng
            var order = await _orderService.GetByIdAsync(request.Id);
            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Kiểm tra trạng thái thanh toán - chỉ cho phép xóa nếu chưa thanh toán
            if (order.PaymentStatus != null &&
                (order.PaymentStatus.Equals(PaymentStatus.Paid, StringComparison.OrdinalIgnoreCase) ||
                 order.PaymentStatus.Equals("Đã thanh toán", StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException("Không thể xóa đơn hàng đã thanh toán.", "ORDER_ALREADY_PAID");
            }

            // Kiểm tra RemainingAmount - nếu đã thanh toán một phần hoặc toàn bộ thì không cho xóa
            // Tính RemainingAmount từ OrderItems (nếu có)
            var calculatedTotal = order.OrderItems?.Sum(oi => oi.TotalPrice) ?? order.TotalPrice;
            var remainingAmount = calculatedTotal; // TODO: Tính từ Payment khi có module Payment
            
            // Nếu remainingAmount = 0 nghĩa là đã thanh toán hết
            if (remainingAmount <= 0 && calculatedTotal > 0)
            {
                throw new UserFriendlyException("Không thể xóa đơn hàng đã thanh toán.", "ORDER_ALREADY_PAID");
            }

            // Xóa đơn hàng
            await _orderService.DeleteAsync(order);

            return Unit.Value;
        }
    }
}

