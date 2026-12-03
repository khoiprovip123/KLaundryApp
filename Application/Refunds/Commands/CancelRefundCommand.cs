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
    /// <summary>Hủy bản ghi hoàn tiền ghi nhầm (đảo, không xóa lịch sử).</summary>
    public class CancelRefundCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string? Reason { get; set; }
    }

    public class CancelRefundCommandHandler : IRequestHandler<CancelRefundCommand, Unit>
    {
        private readonly IOrderService _orderService;
        private readonly IAsyncRepository<Refund> _refundRepository;

        public CancelRefundCommandHandler(IOrderService orderService, IAsyncRepository<Refund> refundRepository)
        {
            _orderService = orderService;
            _refundRepository = refundRepository;
        }

        public async Task<Unit> Handle(CancelRefundCommand request, CancellationToken cancellationToken)
        {
            var refund = await _refundRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Hoàn tiền không tồn tại.", "REFUND_NOT_FOUND");

            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new UserFriendlyException("Hủy hoàn tiền phải nhập lý do.", "CANCEL_REASON_REQUIRED");

            var order = await _orderService.GetWithDetailsAsync(refund.OrderId, cancellationToken);
            if (order == null)
                throw new UserFriendlyException("Đơn hàng liên quan không tồn tại.", "ORDER_NOT_FOUND");

            refund.MarkCancelled(request.Reason, DateTime.UtcNow);
            order.ReverseRefund(refund.Amount);

            await _refundRepository.UpdateAsync(refund);
            await _orderService.UpdateAsync(order);
            return Unit.Value;
        }
    }
}
