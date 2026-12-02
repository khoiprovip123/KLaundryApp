// IMPLEMENTATION INFRASTRUCTURE — file vốn nằm ở Domain/Service, namespace giữ nguyên (Domain.Service) để không phải sửa using nơi gọi.
﻿using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Domain.Service
{
    public class OrderService : BaseService<Order>, IOrderService
    {
        public OrderService(IAsyncRepository<Order> repository, IHttpContextAccessor httpContextAccessor, IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, httpContextAccessor, dbContextProvider)
        {
        }

        public void ComputeAmountForOrder(Order order)
        {
            if (order == null) return;

            order.RecalculateAmounts();
        }

        public async Task<Order?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await SearchQuery(x => x.Id == id)
                .Include(x => x.OrderItems)
                .Include(x => x.PaymentOrders)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public void ComputeAmountForOrderItems(IEnumerable<OrderItem> orderItems)
        {
            if (orderItems == null)
            {
                return;
            }

            foreach (var item in orderItems)
            {
                if (item.IsWeightBased && item.WeightInKg.HasValue)
                {
                    item.TotalPrice = item.UnitPrice * Convert.ToDecimal(item.WeightInKg.Value);
                }
                else
                {
                    item.TotalPrice = item.UnitPrice * item.Quantity;
                }
            }
        }

        public void RollbackPayment(Order order, IEnumerable<PaymentOrder> paymentOrders)
        {
            if (order == null || paymentOrders == null)
            {
                return;
            }
            foreach (var po in paymentOrders)
            {
                order.PaymentOrders.Add(new PaymentOrder
                {
                    OrderId = order.Id,
                    PaymentId = po.PaymentId,
                    AmountAllocated = -po.AmountAllocated,
                });
            }
            ComputeAmountForOrder(order);
        }

        public async override Task<Order> GetByIdAsync(object id)
        {
            var guidId = (Guid)id;
            var order = await SearchQuery(x => x.Id == guidId)
                .Include(x => x.OrderItems)
                .Include(x => x.PaymentOrders)
                .FirstOrDefaultAsync();
            return order ?? throw new KeyNotFoundException("Order not found");
        }

        public override Task UpdateAsync(IEnumerable<Order> entities)
        {
            if (entities.Any(x => x.Residual < 0))
            {
                var wrongOrders = entities.Where(x => x.Residual < 0).ToList();
                throw new UserFriendlyException("Số tiền còn lại của phiếu không được phép âm, vui lòng kiểm tra lại số tiền thanh toán. " + String.Join(", ", wrongOrders.Select(x => x.Code)));
            }


            return base.UpdateAsync(entities);
        }
    }
}

