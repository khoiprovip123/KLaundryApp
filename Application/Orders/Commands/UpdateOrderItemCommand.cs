using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Orders.Commands
{
    public class UpdateOrderItemCommand : IRequest<Unit>
    {
        public Guid OrderItemId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public float? WeightInKg { get; set; }
    }

    public class UpdateOrderItemCommandHandler : IRequestHandler<UpdateOrderItemCommand, Unit>
    {
        private readonly IOrderService _orderService;
        private readonly IAsyncRepository<OrderItem> _orderItemRepository;

        private readonly IWorkContext _workContext;

        public UpdateOrderItemCommandHandler(
            IOrderService orderService,
            IAsyncRepository<OrderItem> orderItemRepository,
            IWorkContext workContext)
        {
            _orderService = orderService;
            _orderItemRepository = orderItemRepository;
            _workContext = workContext;
        }

        public async Task<Unit> Handle(UpdateOrderItemCommand request, CancellationToken cancellationToken)
        {
            // Lấy CompanyId từ WorkContext (fail-closed)
            var companyId = _workContext.CompanyId;
            if (companyId == null)
            {
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");
            }

            // Lấy OrderItem
            var orderItem = await _orderItemRepository.GetByIdAsync(request.OrderItemId);

            if (orderItem == null)
                throw new UserFriendlyException("Chi tiết dịch vụ không tồn tại.", "ORDER_ITEM_NOT_FOUND");

            // Kiểm tra quyền truy cập theo CompanyId
            if (orderItem.CompanyId != companyId)
                throw new UserFriendlyException("Bạn không có quyền cập nhật chi tiết dịch vụ này.", "ORDER_ITEM_ACCESS_DENIED");
            // Validate dữ liệu
            if (request.Quantity < 0)
                throw new UserFriendlyException("Số lượng không được âm.", "INVALID_QUANTITY");

            if (request.UnitPrice < 0)
                throw new UserFriendlyException("Đơn giá không được âm.", "INVALID_UNIT_PRICE");

            if (request.TotalPrice < 0)
                throw new UserFriendlyException("Thành tiền không được âm.", "INVALID_TOTAL_PRICE");

            if (orderItem.IsWeightBased && request.WeightInKg.HasValue && request.WeightInKg.Value < 0)
                throw new UserFriendlyException("Số kg không được âm.", "INVALID_WEIGHT");

            orderItem.UpdateDetails(request.Quantity, request.UnitPrice, request.TotalPrice, request.WeightInKg);

            // Lưu OrderItem
            await _orderItemRepository.UpdateAsync(orderItem);

            var order = await _orderService.GetWithDetailsAsync(orderItem.OrderId, cancellationToken);

            // Tính lại tổng tiền của Order
            if (order != null)
            {
                order.RecalculateAmounts();
                await _orderService.UpdateAsync(order);
            }

            return Unit.Value;
        }
    }
}

