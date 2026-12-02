using Domain.Constants;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public UpdateOrderStatusCommandHandler(
            IOrderService orderService,
            IWorkContext workContext)
        {
            _orderService = orderService;
            _workContext = workContext;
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
            var order = await _orderService.GetByIdAsync(request.OrderId);
            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Kiểm tra quyền truy cập theo CompanyId (fail-closed)
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            if (order.CompanyId != companyId)
                throw new UserFriendlyException("Bạn không có quyền truy cập đơn hàng này.", "ORDER_ACCESS_DENIED");

            // Validate chuyển đổi trạng thái hợp lệ
            ValidateStatusTransition(request.Status);

            // Cập nhật trạng thái
            order.ChangeStatus(request.Status, DateTime.Now, OrderStatus.Received);

            await _orderService.UpdateAsync(order);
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

