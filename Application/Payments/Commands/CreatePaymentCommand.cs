using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Payments.Commands
{
    public class CreatePaymentCommand : IRequest<Guid?>
    {
        public Guid OrderId { get; set; }

        /// <summary>Tuỳ chọn. Không gửi → server lấy từ đơn. Gửi khác khách của đơn → bị chặn.</summary>
        public Guid? PartnerId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string? Note { get; set; }

        /// <summary>Voucher/phần thưởng của khách chọn áp dụng khi thu tiền (tùy chọn).</summary>
        public List<Guid>? CustomerRewardIds { get; set; }

        /// <summary>Promotion giảm giá tức thời chọn áp dụng khi thu tiền (tùy chọn).</summary>
        public List<Guid>? PromotionIds { get; set; }

        /// <summary>"Thanh toán và giao": thu tiền kèm chuyển đơn sang Delivered (tùy chọn).</summary>
        public bool MarkDelivered { get; set; }

        /// <summary>
        /// Quyết định khách của phiếu thu: client gửi thì phải khớp khách của đơn,
        /// không gửi thì lấy từ đơn (nguồn chuẩn cho công nợ theo khách).
        /// Static để test được rule tiền không phụ thuộc handler/DI.
        /// </summary>
        public static Guid? ResolvePartnerId(Guid? requestPartnerId, Guid? orderPartnerId)
        {
            if (requestPartnerId.HasValue && orderPartnerId.HasValue
                && requestPartnerId.Value != orderPartnerId.Value)
            {
                throw new UserFriendlyException(
                    "Khách hàng thanh toán không khớp khách hàng của đơn hàng.", "PARTNER_MISMATCH");
            }

            return requestPartnerId ?? orderPartnerId;
        }

        /// <summary>
        /// Check tiền tối thiểu của dịch vụ theo kg — chặn ở bước thanh toán (tạo đơn vẫn tự do để tạo nhanh).
        /// Chỉ check dòng đã cân (kg &gt; 0); dòng chưa cân bỏ qua. Static để test được rule tiền không phụ thuộc handler/DI.
        /// </summary>
        public static void EnsureMinimumCharges(Order order)
        {
            var violations = (order.OrderItems ?? new List<OrderItem>())
                .Where(oi => oi.IsWeightBased && (oi.WeightInKg ?? 0) > 0 && oi.Service != null)
                .Select(oi => new { Item = oi, Min = OrderItem.MinimumChargeFor(oi.Service, oi.UnitPrice) })
                .Where(x => x.Min > 0 && x.Item.TotalPrice < x.Min)
                .ToList();

            if (violations.Count > 0)
                throw new UserFriendlyException(
                    string.Join(" ", violations.Select(x =>
                        $"Dịch vụ \"{x.Item.ServiceName}\": thành tiền {x.Item.TotalPrice:N0}₫ nhỏ hơn tiền tối thiểu {x.Min:N0}₫, vui lòng xem lại cấu hình dịch vụ.")),
                    "ORDER_ITEM_BELOW_MINIMUM_CHARGE");
        }
    }

    public class CreatePaymentCommandHandler : IRequestHandler<CreatePaymentCommand, Guid?>
    {
        private readonly IOrderService _orderService;
        private readonly IPartnerService _partnerService;
        private readonly IIRSequenceService _sequenceService;
        private readonly IAsyncRepository<Payment> _paymentRepository;
        private readonly Loyalty.OrderLoyaltyService _loyaltyService;
        private readonly Promotions.OrderPromotionService _promotionService;
        private readonly IWorkContext _workContext;

        public CreatePaymentCommandHandler(
            IOrderService orderService,
            IPartnerService partnerService,
            IIRSequenceService sequenceService,
            IAsyncRepository<Payment> paymentRepository,
            Loyalty.OrderLoyaltyService loyaltyService,
            Promotions.OrderPromotionService promotionService,
            IWorkContext workContext)
        {
            _orderService = orderService;
            _partnerService = partnerService;
            _sequenceService = sequenceService;
            _paymentRepository = paymentRepository;
            _loyaltyService = loyaltyService;
            _promotionService = promotionService;
            _workContext = workContext;
        }

        public async Task<Guid?> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
        {
            // Validate Order - Load với PaymentOrders để tính toán chính xác
            var order = await _orderService.GetWithDetailsAsync(request.OrderId, cancellationToken);

            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Check tiền tối thiểu của dịch vụ theo kg — nơi duy nhất áp rule (tạo đơn/sửa dòng tự do).
            CreatePaymentCommand.EnsureMinimumCharges(order);

            // Partner: ưu tiên nguồn từ đơn; client chỉ được gửi nếu khớp.
            var partnerId = CreatePaymentCommand.ResolvePartnerId(request.PartnerId, order.PartnerId);
            if (partnerId != null && await _partnerService.GetByIdAsync(partnerId.Value) == null)
                throw new UserFriendlyException("Khách hàng không tồn tại.", "PARTNER_NOT_FOUND");

            // Tính toán lại số tiền đã thanh toán và còn lại
            order.RecalculateAmounts();

            if (order.Residual <= 0)
                throw new UserFriendlyException("Đơn hàng đã được thanh toán đủ.", "ORDER_ALREADY_PAID");

            // Áp ưu đãi nhân viên chọn (backend tự tính lại discount, không tin client).
            foreach (var rewardId in (request.CustomerRewardIds ?? new List<Guid>()).Distinct())
                await _promotionService.RedeemRewardAsync(order, rewardId, _workContext.UserId);
            foreach (var promotionId in (request.PromotionIds ?? new List<Guid>()).Distinct())
                await _promotionService.ApplyInstantPromotionAsync(order, promotionId);

            order.RecalculateAmounts();

            // "Thanh toán và giao": chuyển Delivered TRƯỚC khi lưu để loyalty/milestone
            // được đánh giá đúng trong cùng transaction như luồng đổi trạng thái riêng.
            var wasDelivered = order.Status == Domain.Constants.OrderStatus.Delivered;
            if (request.MarkDelivered && !wasDelivered)
                order.ChangeStatus(Domain.Constants.OrderStatus.Delivered, DateTime.UtcNow, Domain.Constants.OrderStatus.Received);

            // Ưu đãi phủ hết công nợ → không phát sinh phiếu thu, đơn coi như đã thanh toán đủ.
            if (order.Residual <= 0)
            {
                await _orderService.UpdateAsync(order);
                if (order.Status == Domain.Constants.OrderStatus.Delivered)
                {
                    await _loyaltyService.AwardOrderAsync(order);
                    if (!wasDelivered)
                        await _promotionService.EvaluateMilestonesAsync(order);
                }
                return null;
            }

            // Validate số tiền thanh toán
            if (request.Amount <= 0)
                throw new UserFriendlyException("Số tiền thanh toán phải lớn hơn 0.", "INVALID_AMOUNT");

            // MVP: không cho nhận vượt công nợ (tiền dư không được biến mất).
            // Nếu sau này cần tiền đặt trước thì làm nghiệp vụ số dư khách riêng, có ledger.
            if (request.Amount > order.Residual)
                throw new UserFriendlyException(
                    $"Số tiền thanh toán vượt số còn phải thu ({order.Residual:N0}đ). Vui lòng nhập số tiền nhỏ hơn hoặc bằng.",
                    "AMOUNT_EXCEEDS_REMAINING");

            // Tạo mã thanh toán từ sequence
            var paymentCode = await _sequenceService.GetNextRefAsync("Payment", cancellationToken);

            // Tạo Payment. Client không gửi ngày (datetime default) → lấy giờ hiện tại,
            // tránh ghi phiếu thu mồ côi ngày 0001-01-01 làm lệch báo cáo dòng tiền.
            var payment = new Payment
            {
                PaymentCode = paymentCode,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                PartnerId = partnerId,
                PaymentDate = request.PaymentDate == default ? DateTime.UtcNow : request.PaymentDate,
                Note = request.Note
            };

            // Liên kết Payment với Order, tính lại số tiền và trạng thái thanh toán
            order.ApplyPayment(payment, request.Amount);

            // Lưu Payment và cập nhật Order
            await _paymentRepository.InsertAsync(payment);
            await _orderService.UpdateAsync(order);

            // Loyalty policy "cộng khi thu đủ": thu đủ lần này → cộng lượt/điểm (idempotent).
            if (order.Residual <= 0 && order.Status == Domain.Constants.OrderStatus.Delivered)
                await _loyaltyService.AwardOrderAsync(order);

            // Đơn vừa chuyển Delivered: đánh giá milestone promotions (như luồng đổi trạng thái).
            if (!wasDelivered && order.Status == Domain.Constants.OrderStatus.Delivered)
                await _promotionService.EvaluateMilestonesAsync(order);

            return payment.Id;
        }
    }
}

