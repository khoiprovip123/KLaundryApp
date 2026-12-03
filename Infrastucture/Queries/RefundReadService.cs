using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Refunds.Abstractions;
using Domain.Constants;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class RefundReadService : IRefundReadService
    {
        private readonly LaundryDbContext _dbContext;

        public RefundReadService(LaundryDbContext dbContext) => _dbContext = dbContext;

        public async Task<PagedResult<RefundDto>> GetRefundsAsync(
            int limit, int offset,
            Guid? orderId, Guid? partnerId, string? status,
            DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken)
        {
            var query = _dbContext.Refunds.AsNoTracking();

            if (orderId.HasValue) query = query.Where(r => r.OrderId == orderId);
            if (partnerId.HasValue) query = query.Where(r => r.PartnerId == partnerId);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status);
            if (dateFrom.HasValue)
                query = query.Where(r => r.RefundDate >= dateFrom.Value);
            if (dateTo.HasValue)
                query = query.Where(r => r.RefundDate < dateTo.Value.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(r =>
                    r.RefundCode.Contains(keyword) ||
                    (r.Reason != null && r.Reason.Contains(keyword)) ||
                    r.Order.Code.Contains(keyword) ||
                    (r.Partner != null && r.Partner.Name.Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;

            var items = await query
                .OrderByDescending(r => r.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .Select(r => new RefundDto
                {
                    Id = r.Id,
                    RefundCode = r.RefundCode,
                    OrderId = r.OrderId,
                    OrderCode = r.Order.Code,
                    PartnerId = r.PartnerId,
                    PartnerName = r.Partner != null ? r.Partner.Name : string.Empty,
                    Amount = r.Amount,
                    PaymentMethod = r.PaymentMethod,
                    RefundDate = r.RefundDate,
                    Reason = r.Reason,
                    Status = r.Status,
                    CreatedByName = r.CreatedBy != null ? r.CreatedBy.UserName : null,
                    DateCreated = r.DateCreated
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<RefundDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<RefundDto?> GetRefundByIdAsync(Guid refundId, CancellationToken cancellationToken)
        {
            return await _dbContext.Refunds.AsNoTracking()
                .Where(r => r.Id == refundId)
                .Select(r => new RefundDto
                {
                    Id = r.Id,
                    RefundCode = r.RefundCode,
                    OrderId = r.OrderId,
                    OrderCode = r.Order.Code,
                    PartnerId = r.PartnerId,
                    PartnerName = r.Partner != null ? r.Partner.Name : string.Empty,
                    Amount = r.Amount,
                    PaymentMethod = r.PaymentMethod,
                    RefundDate = r.RefundDate,
                    Reason = r.Reason,
                    Status = r.Status,
                    CreatedByName = r.CreatedBy != null ? r.CreatedBy.UserName : null,
                    DateCreated = r.DateCreated
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
