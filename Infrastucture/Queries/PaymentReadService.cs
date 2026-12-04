using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class PaymentReadService : IPaymentReadService
    {
        private readonly LaundryDbContext _dbContext;

        public PaymentReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<PaymentDto>> GetPaymentsAsync(
            int limit,
            int offset,
            Guid? orderId,
            Guid? partnerId,
            string? search,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken)
        {
            var query = _dbContext.Payments
                .AsNoTracking();

            if (orderId.HasValue)
                query = query.Where(p => p.PaymentOrders.Any(po => po.OrderId == orderId.Value));

            if (partnerId.HasValue)
                query = query.Where(p => p.PartnerId == partnerId.Value);

            if (dateFrom.HasValue)
                query = query.Where(p => p.PaymentDate >= dateFrom.Value.AbsoluteBeginOfDate());

            if (dateTo.HasValue)
            {
                // Bao trùm trọn ngày của DateTo (client thường gửi yyyy-MM-dd).
                var dateToExclusive = dateTo.Value.AbsoluteBeginOfDate().AddDays(1);
                query = query.Where(p => p.PaymentDate < dateToExclusive);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(p =>
                    p.PaymentCode.Contains(keyword) ||
                    (p.Note != null && p.Note.Contains(keyword)) ||
                    (p.Partner != null && p.Partner.Name != null && p.Partner.Name.Contains(keyword)) ||
                    (p.Partner != null && p.Partner.Ref != null && p.Partner.Ref.Contains(keyword)) ||
                    (p.Partner != null && p.Partner.Phone != null && p.Partner.Phone.Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);

            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;

            var items = await query
                .OrderByDescending(p => p.DateCreated)
                .Skip(safeOffset)
                .Take(safeLimit)
                // ponytail: 1 hàng / Payment (endpoint /payments, xoá theo payment.Id).
                // Nếu 1 Payment phân bổ nhiều Order thì OrderId/OrderCode lấy đơn đầu tiên.
                .Select(p => new PaymentDto
                {
                    Id = p.Id,
                    PaymentId = p.Id,
                    PartnerId = p.PartnerId,
                    PartnerName = p.Partner != null ? (p.Partner.Name ?? string.Empty) : string.Empty,
                    PartnerRef = p.Partner != null ? (p.Partner.Ref ?? string.Empty) : string.Empty,
                    Amount = p.Amount,
                    PaymentMethod = p.PaymentMethod ?? string.Empty,
                    PaymentDate = p.PaymentDate,
                    Note = p.Note,
                    PaymentCode = p.PaymentCode ?? string.Empty,
                    Status = p.Status ?? FinanceEntryStatus.Active,
                    DateCreated = p.DateCreated,
                    DateUpdated = p.LastUpdated,
                    OrderId = p.PaymentOrders.Select(po => (Guid?)po.OrderId).FirstOrDefault(),
                    OrderCode = p.PaymentOrders.Select(po => po.Order.Code).FirstOrDefault() ?? string.Empty,
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<PaymentDto>(totalItems, safeOffset, safeLimit)
            {
                Items = items
            };
        }

        public async Task<PaymentDto?> GetPaymentByIdAsync(
            Guid paymentId,
            CancellationToken cancellationToken)
        {
            // Global filter đã loại payment khác company → chỉ còn nhánh "không tồn tại".
            return await _dbContext.Payments
                .AsNoTracking()
                .Where(p => p.Id == paymentId)
                .Select(p => new PaymentDto
                {
                    Id = p.Id,
                    PaymentId = p.Id,
                    OrderId = p.PaymentOrders.Select(po => (Guid?)po.OrderId).FirstOrDefault(),
                    OrderCode = p.PaymentOrders.Select(po => po.Order.Code).FirstOrDefault() ?? string.Empty,
                    PartnerId = p.PartnerId,
                    PartnerName = p.Partner != null ? (p.Partner.Name ?? string.Empty) : string.Empty,
                    PartnerRef = p.Partner != null ? (p.Partner.Ref ?? string.Empty) : string.Empty,
                    Amount = p.Amount,
                    PaymentMethod = p.PaymentMethod ?? string.Empty,
                    PaymentDate = p.PaymentDate,
                    Note = p.Note,
                    PaymentCode = p.PaymentCode ?? string.Empty,
                    Status = p.Status ?? FinanceEntryStatus.Active,
                    DateCreated = p.DateCreated,
                    DateUpdated = p.LastUpdated,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IEnumerable<PaymentDto>> GetOrderPaymentsAsync(
            Guid orderId,
            CancellationToken cancellationToken)
        {
            return await _dbContext.Set<PaymentOrder>()
                .AsNoTracking()
                .Where(x => x.OrderId == orderId)
                .Select(x => new PaymentDto
                {
                    PaymentId = x.PaymentId,
                    PartnerName = x.Order.Partner != null ? x.Order.Partner.Name : null,
                    PartnerRef = x.Order.Partner != null ? x.Order.Partner.Ref : null,
                    Amount = x.AmountAllocated,
                    PaymentCode = x.Payment.PaymentCode != null ? x.Payment.PaymentCode : null,
                    PaymentDate = x.Payment.PaymentDate != null ? x.Payment.PaymentDate : null,
                    PaymentMethod = x.Payment.PaymentMethod != null ? x.Payment.PaymentMethod : null,
                    Note = x.Payment.Note,
                    Status = x.Payment.Status ?? FinanceEntryStatus.Active,
                })
                .ToListAsync(cancellationToken);
        }
    }
}
