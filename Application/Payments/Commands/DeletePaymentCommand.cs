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
    public class DeletePaymentCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeletePaymentCommandHandler : IRequestHandler<DeletePaymentCommand, Unit>
    {
        private readonly IPaymentService _paymentService;
        private readonly IOrderService _orderService;
        private readonly IAsyncRepository<PaymentOrder> _paymentOrderRepository;
        private readonly IWorkContext _workContext;

        public DeletePaymentCommandHandler(
            IPaymentService paymentService,
            IOrderService orderService,
            IAsyncRepository<PaymentOrder> paymentOrderRepository,
            IWorkContext workContext)
        {
            _paymentService = paymentService;
            _orderService = orderService;
            _paymentOrderRepository = paymentOrderRepository;
            _workContext = workContext;
        }

        public async Task<Unit> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
        {
            var companyId = _workContext?.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            // GetByIdAsync đi qua global query filter → payment khác company trả null (PAYMENT_NOT_FOUND).
            var payment = await _paymentService.GetByIdAsync(request.Id);
            if (payment == null)
                throw new UserFriendlyException("Thanh toán không tồn tại.", "PAYMENT_NOT_FOUND");

            // SearchQuery (TRACKED) — không dùng SearchAsync (AsNoTracking): PaymentOrders
            // còn được load qua navigation của Order bên dưới; trộn 2 instance cùng key
            // làm EF throw "another instance with the key value is already being tracked".
            var paymentOrders = _paymentOrderRepository
                .SearchQuery(po => po.PaymentId == payment.Id)
                .ToList();

            if (paymentOrders.Count == 0)
            {
                await _paymentService.DeleteAsync(payment);
                return Unit.Value;
            }

            var orderIds = paymentOrders
                .Select(po => po.OrderId)
                .Distinct()
                .ToList();

            var ordersToUpdate = new Dictionary<Guid, Order>();
            foreach (var orderId in orderIds)
            {
                var order = await _orderService.GetWithDetailsAsync(orderId, cancellationToken);
                if (order == null)
                    continue;

                ordersToUpdate[orderId] = order;
            }

            // autoSave: false — nếu save ngay, EF detach PaymentOrder khỏi navigation của Order,
            // RemovePaymentAllocations bên dưới không tìm thấy → PaidAmount/Status không được recalc.
            await _paymentOrderRepository.DeleteAsync(paymentOrders, autoSave: false);

            foreach (var order in ordersToUpdate.Values)
            {
                // Xoá PaymentOrders của payment này + recalculate amounts/payment status.
                order.RemovePaymentAllocations(payment.Id);
            }

            if (ordersToUpdate.Count > 0)
            {
                await _orderService.UpdateAsync(ordersToUpdate.Values);
            }

            await _paymentService.DeleteAsync(payment);

            return Unit.Value;
        }
    }
}
