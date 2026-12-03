using Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Refunds.Abstractions
{
    /// <summary>Read-side hoàn tiền. Tenant isolation do global query filter đảm bảo.</summary>
    public interface IRefundReadService
    {
        Task<PagedResult<RefundDto>> GetRefundsAsync(
            int limit, int offset,
            Guid? orderId, Guid? partnerId, string? status,
            DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken);

        Task<RefundDto?> GetRefundByIdAsync(Guid refundId, CancellationToken cancellationToken);
    }
}
