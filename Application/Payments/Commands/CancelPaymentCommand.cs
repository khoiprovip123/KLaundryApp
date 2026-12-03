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
    public class CancelPaymentCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string? Reason { get; set; }
    }

    public class CancelPaymentCommandHandler : IRequestHandler<CancelPaymentCommand, Unit>
    {
        private readonly IOrderService _orderService;
        private readonly IAsyncRepository<PaymentOrder> _paymentOrderRepository;
        private readonly IAsyncRepository<Payment> _paymentRepository;

        public CancelPaymentCommandHandler(
            IOrderService orderService,
            IAsyncRepository<PaymentOrder> paymentOrderRepository,
            IAsyncRepository<Payment> paymentRepository)
        {
            _orderService = orderService;
            _paymentOrderRepository = paymentOrderRepository;
            _paymentRepository = paymentRepository;
        }

        public async Task<Unit> Handle(CancelPaymentCommand request, CancellationToken cancellationToken)
        {
            // Load Payment với PaymentOrders
            var payment = await _paymentRepository.GetByIdAsync(request.Id);
            if (payment == null)
                throw new UserFriendlyException("Thanh toán không tồn tại.", "PAYMENT_NOT_FOUND");

            // Load các PaymentOrder của Payment này
            var existingPaymentOrders = await _paymentOrderRepository.SearchAsync(po => po.PaymentId == payment.Id);

            // Kiểm tra Payment đã bị hủy chưa (theo trạng thái — đảo allocation vẫn giữ lịch sử)
            if (payment.Status == Domain.Constants.FinanceEntryStatus.Cancelled)
                throw new UserFriendlyException("Thanh toán này đã được hủy trước đó.", "PAYMENT_ALREADY_CANCELLED");

            // Load các PaymentOrder dương (chưa bị rollback) để rollback
            var positivePaymentOrders = existingPaymentOrders
                .Where(po => po.AmountAllocated > 0)
                .ToList();

            if (!positivePaymentOrders.Any())
                throw new UserFriendlyException("Không có thanh toán nào để hủy.", "NO_PAYMENT_TO_CANCEL");

            // Lấy danh sách OrderId duy nhất
            var orderIds = positivePaymentOrders
                .Select(po => po.OrderId)
                .Distinct()
                .ToList();

            // Load các Order với đầy đủ PaymentOrders và OrderItems
            var ordersToUpdate = new Dictionary<Guid, Order>();
            foreach (var orderId in orderIds)
            {
                var order = await _orderService.GetWithDetailsAsync(orderId, cancellationToken);

                if (order == null)
                    continue;

                ordersToUpdate[orderId] = order;
            }

            // Rollback bằng cách tạo PaymentOrder với AmountAllocated âm (chuẩn ERP)
            foreach (var order in ordersToUpdate.Values)
            {
                var paymentOrdersToRollback = positivePaymentOrders
                    .Where(po => po.OrderId == order.Id)
                    .ToList();

                foreach (var po in paymentOrdersToRollback)
                {
                    order.RollbackPaymentAllocation(payment.Id, po.AmountAllocated);
                }
            }

            // Cập nhật các Order (bao gồm các PaymentOrder rollback)
            if (ordersToUpdate.Any())
            {
                await _orderService.UpdateAsync(ordersToUpdate.Values);
            }

            // Đánh dấu hủy với lý do (bắt buộc — reversal phải có audit)
            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new UserFriendlyException("Hủy thanh toán phải nhập lý do.", "CANCEL_REASON_REQUIRED");
            payment.MarkCancelled(request.Reason, DateTime.UtcNow);
            await _paymentRepository.UpdateAsync(payment);

            return Unit.Value;
        }
    }
}

