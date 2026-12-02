// IMPLEMENTATION INFRASTRUCTURE — file vốn nằm ở Domain/Service, namespace giữ nguyên (Domain.Service) để không phải sửa using nơi gọi.
using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Domain.Service
{
    public class PaymentService : BaseService<Payment>, IPaymentService
    {
        private readonly IOrderService _orderService;
        private readonly IPaymentOrderService _paymentOrderService;
        private readonly IWorkContext _workContext;

        public PaymentService(
            IAsyncRepository<Payment> repository,
            IHttpContextAccessor httpContextAccessor,
            IOrderService orderService,
            IPaymentOrderService paymentOrderService,
            IWorkContext workContext,
            IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, httpContextAccessor, dbContextProvider)
        {
            _orderService = orderService;
            _paymentOrderService = paymentOrderService;
            _workContext = workContext;
        }

        public async Task DeletePaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            var companyId = _workContext?.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var payment = await GetByIdAsync(paymentId);
            if (payment == null)
                throw new UserFriendlyException("Thanh toán không tồn tại.", "PAYMENT_NOT_FOUND");

            if (payment.CompanyId != companyId)
                throw new UserFriendlyException("Bạn không có quyền xóa thanh toán này.", "PAYMENT_ACCESS_DENIED");

            var paymentOrders = await _paymentOrderService.SearchQuery(po => po.PaymentId == payment.Id)
                .ToListAsync(cancellationToken);

            if (!paymentOrders.Any())
            {
                await DeleteAsync(payment);
                return;
            }

            var orderIds = paymentOrders
                .Select(po => po.OrderId)
                .Distinct()
                .ToList();

            var ordersToUpdate = new Dictionary<Guid, Order>();
            foreach (var orderId in orderIds)
            {
                var order = await _orderService.SearchQuery(o => o.Id == orderId)
                    .Include(o => o.OrderItems)
                    .Include(o => o.PaymentOrders)
                    .FirstOrDefaultAsync(cancellationToken);

                if (order == null)
                    continue;

                if (order.CompanyId != companyId)
                    throw new UserFriendlyException($"Đơn hàng {order.Code} không thuộc cửa hàng này.", "ORDER_COMPANY_MISMATCH");

                ordersToUpdate[orderId] = order;
            }

            await _paymentOrderService.DeleteAsync(paymentOrders);

            foreach (var order in ordersToUpdate.Values)
            {
                var paymentOrdersToRemove = order.PaymentOrders
                    .Where(po => po.PaymentId == payment.Id)
                    .ToList();

                foreach (var paymentOrder in paymentOrdersToRemove)
                {
                    order.PaymentOrders.Remove(paymentOrder);
                }

                _orderService.ComputeAmountForOrder(order);
                order.PaymentStatus = GetPaymentStatus(order);
            }

            if (ordersToUpdate.Any())
            {
                await _orderService.UpdateAsync(ordersToUpdate.Values);
            }

            await DeleteAsync(payment);
        }

        private static string GetPaymentStatus(Order order)
        {
            if (order.Residual <= 0)
            {
                return "paid";
            }

            if (order.PaidAmount > 0)
            {
                return "partially_paid";
            }

            return "unpaid";
        }
    }
}

