using Domain.Constants;
using Domain.Entity;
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
    public class CreateOrderCommand : IRequest<Guid>
    {
        public Guid PartnerId { get; set; }
        public List<CreateOrderItemRequest> OrderItems { get; set; } = new List<CreateOrderItemRequest>();
        public string? Notes { get; set; }

        /// <summary>Voucher/phần thưởng của khách muốn dùng cho đơn này (tùy chọn).</summary>
        public Guid? CustomerRewardId { get; set; }
    }

    public class CreateOrderItemRequest
    {
        public Guid ServiceId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public bool IsWeightBased { get; set; }
        public float WeightInKg { get; set; }

    }

    public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
    {
        private readonly IOrderService _orderService;
        private readonly IPartnerService _partnerService;
        private readonly IAsyncRepository<Service> _serviceRepository;
        private readonly IIRSequenceService _sequenceService;
        private readonly Promotions.OrderPromotionService _promotionService;
        private readonly IWorkContext _workContext;

        public CreateOrderCommandHandler(
            IOrderService orderService,
            IPartnerService partnerService,
            IAsyncRepository<Service> serviceRepository,
            IIRSequenceService sequenceService,
            Promotions.OrderPromotionService promotionService,
            IWorkContext workContext)
        {
            _orderService = orderService;
            _partnerService = partnerService;
            _serviceRepository = serviceRepository;
            _sequenceService = sequenceService;
            _promotionService = promotionService;
            _workContext = workContext;
        }

        public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
        {
            // Validate Partner
            var partner = await _partnerService.GetByIdAsync(request.PartnerId);
            if (partner == null)
                throw new UserFriendlyException("Khách hàng không tồn tại.", "PARTNER_NOT_FOUND");

            // Validate và lấy thông tin Services
            var serviceIds = request.OrderItems.Select(x => x.ServiceId).Distinct().ToList();
            var services = await _serviceRepository.SearchAsync(s => serviceIds.Contains(s.Id) && s.Active);

            if (services.Count != serviceIds.Count)
                throw new UserFriendlyException("Một hoặc nhiều dịch vụ không tồn tại hoặc không hoạt động.", "SERVICE_NOT_FOUND");

            // Tạo mã đơn hàng
            var orderCode = await _sequenceService.GetNextRefAsync("Order", cancellationToken);

            // Tạo Order với trạng thái Received (đã nhận đồ)
            var receivedTime = DateTime.UtcNow;
            var order = new Order(
                code: orderCode,
                partnerId: request.PartnerId,
                addressText: null,
                requestedPickupTime: null,
                receivedTime: receivedTime,
                status: OrderStatus.Received, // Trạng thái khởi tạo: Đã nhận đồ
                paymentStatus: PaymentStatus.Unpaid, // Trạng thái thanh toán mặc định
                notes: request.Notes
            );

            // Thêm OrderItems vào Order
            foreach (var itemRequest in request.OrderItems)
            {
                var service = services.FirstOrDefault(s => s.Id == itemRequest.ServiceId);
                if (service == null)
                    throw new UserFriendlyException($"Dịch vụ với ID {itemRequest.ServiceId} không tồn tại.", "SERVICE_NOT_FOUND");

                // Lưu giá mà FE gửi xuống (có thể đã được chỉnh sửa khi tạo order)
                // Lưu UnitOfMeasure từ Service để đảm bảo tính nhất quán khi in đơn hàng
                var orderItem = new OrderItem(
                    itemRequest.ServiceId,
                    service.Name,
                    itemRequest.UnitPrice,
                    itemRequest.Quantity,
                    service.UnitOfMeasure ?? "kg",
                    itemRequest.TotalPrice,
                    itemRequest.IsWeightBased,
                    itemRequest.WeightInKg
                );

                order.AddItem(orderItem);
            }

            // Lưu Order (sẽ tự động lưu OrderItems do navigation property)
            await _orderService.CreateAsync(order);

            // Áp promotion giảm giá tức thời (tự động, chọn discount tốt nhất) — backend tự tính.
            await _promotionService.ApplyInstantPromotionsAsync(order);

            // Dùng voucher/phần thưởng của khách nếu chọn (một lần, unique index chống trùng).
            if (request.CustomerRewardId.HasValue)
                await _promotionService.RedeemRewardAsync(order, request.CustomerRewardId.Value, _workContext.UserId);

            await _orderService.UpdateAsync(order);

            return order.Id;
        }
    }
}

