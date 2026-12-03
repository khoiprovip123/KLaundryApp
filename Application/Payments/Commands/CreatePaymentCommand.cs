using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Payments.Commands
{
    public class CreatePaymentCommand : IRequest<Guid>
    {
        public Guid OrderId { get; set; }
        public Guid PartnerId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string? Note { get; set; }
    }

    public class CreatePaymentCommandHandler : IRequestHandler<CreatePaymentCommand, Guid>
    {
        private readonly IOrderService _orderService;
        private readonly IPartnerService _partnerService;
        private readonly IIRSequenceService _sequenceService;
        private readonly IAsyncRepository<Payment> _paymentRepository;
        private readonly Loyalty.OrderLoyaltyService _loyaltyService;

        public CreatePaymentCommandHandler(
            IOrderService orderService,
            IPartnerService partnerService,
            IIRSequenceService sequenceService,
            IAsyncRepository<Payment> paymentRepository,
            Loyalty.OrderLoyaltyService loyaltyService)
        {
            _orderService = orderService;
            _partnerService = partnerService;
            _sequenceService = sequenceService;
            _paymentRepository = paymentRepository;
            _loyaltyService = loyaltyService;
        }

        public async Task<Guid> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
        {
            // Validate Order - Load với PaymentOrders để tính toán chính xác
            var order = await _orderService.GetWithDetailsAsync(request.OrderId, cancellationToken);

            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            // Validate Partner
            var partner = await _partnerService.GetByIdAsync(request.PartnerId);
            if (partner == null)
                throw new UserFriendlyException("Khách hàng không tồn tại.", "PARTNER_NOT_FOUND");

            // Validate số tiền thanh toán
            if (request.Amount <= 0)
                throw new UserFriendlyException("Số tiền thanh toán phải lớn hơn 0.", "INVALID_AMOUNT");

            // Tính toán lại số tiền đã thanh toán và còn lại
            order.RecalculateAmounts();

            // Validate số tiền còn lại
            if (order.Residual <= 0)
                throw new UserFriendlyException("Đơn hàng đã được thanh toán đủ.", "ORDER_ALREADY_PAID");

            // MVP: không cho nhận vượt công nợ (tiền dư không được biến mất).
            // Nếu sau này cần tiền đặt trước thì làm nghiệp vụ số dư khách riêng, có ledger.
            if (request.Amount > order.Residual)
                throw new UserFriendlyException(
                    $"Số tiền thanh toán vượt số còn phải thu ({order.Residual:N0}đ). Vui lòng nhập số tiền nhỏ hơn hoặc bằng.",
                    "AMOUNT_EXCEEDS_REMAINING");

            // Tạo mã thanh toán từ sequence
            var paymentCode = await _sequenceService.GetNextRefAsync("Payment", cancellationToken);

            // Tạo Payment
            var payment = new Payment
            {
                PaymentCode = paymentCode,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                PartnerId = request.PartnerId,
                PaymentDate = request.PaymentDate,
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

            return payment.Id;
        }
    }
}

