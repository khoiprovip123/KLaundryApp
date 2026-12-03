using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Refunds.Commands
{
    /// <summary>
    /// Ghi nhận hoàn tiền thực tế cho một đơn (một phần hoặc toàn phần).
    /// Không dùng để hủy payment ghi nhầm — đó là CancelPaymentCommand.
    /// </summary>
    public class CreateRefundCommand : IRequest<Guid>
    {
        public Guid OrderId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime RefundDate { get; set; }
        public string? Reason { get; set; }
        public Guid? PaymentId { get; set; }
    }

    public class CreateRefundCommandHandler : IRequestHandler<CreateRefundCommand, Guid>
    {
        private readonly IOrderService _orderService;
        private readonly IIRSequenceService _sequenceService;
        private readonly IAsyncRepository<Refund> _refundRepository;

        public CreateRefundCommandHandler(
            IOrderService orderService,
            IIRSequenceService sequenceService,
            IAsyncRepository<Refund> refundRepository)
        {
            _orderService = orderService;
            _sequenceService = sequenceService;
            _refundRepository = refundRepository;
        }

        public async Task<Guid> Handle(CreateRefundCommand request, CancellationToken cancellationToken)
        {
            var order = await _orderService.GetWithDetailsAsync(request.OrderId, cancellationToken)
                ?? throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            if (request.Amount <= 0)
                throw new UserFriendlyException("Số tiền hoàn phải lớn hơn 0.", "INVALID_AMOUNT");

            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new UserFriendlyException("Hoàn tiền phải có lý do.", "REFUND_REASON_REQUIRED");

            // Tổng hoàn hợp lệ không được vượt số tiền đã thu còn có thể hoàn.
            var refundable = order.PaidAmount - order.RefundedAmount;
            if (request.Amount > refundable)
                throw new UserFriendlyException(
                    $"Số tiền hoàn vượt mức có thể hoàn ({refundable:N0}đ).", "REFUND_EXCEEDS_REFUNDABLE");

            var refundCode = await _sequenceService.GetNextRefAsync("Refund", cancellationToken);

            var refund = new Refund
            {
                RefundCode = refundCode,
                OrderId = order.Id,
                PartnerId = order.PartnerId,
                PaymentId = request.PaymentId,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                RefundDate = request.RefundDate,
                Reason = request.Reason
            };

            order.ApplyRefund(request.Amount);
            await _refundRepository.InsertAsync(refund);
            await _orderService.UpdateAsync(order);

            return refund.Id;
        }
    }
}
