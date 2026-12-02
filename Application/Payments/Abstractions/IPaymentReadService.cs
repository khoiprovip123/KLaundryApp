using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Payments.Abstractions
{
    /// <summary>
    /// Read-side của Payment. Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// Company luôn được truyền tường minh (không dùng IWorkContext trong service).
    /// </summary>
    public interface IPaymentReadService
    {
        Task<PagedResult<PaymentDto>> GetPaymentsAsync(
            Guid companyId,
            int limit,
            int offset,
            Guid? orderId,
            Guid? partnerId,
            string? search,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company.</summary>
        Task<PaymentDto?> GetPaymentByIdAsync(
            Guid companyId,
            Guid paymentId,
            CancellationToken cancellationToken);

        Task<IEnumerable<PaymentDto>> GetOrderPaymentsAsync(
            Guid companyId,
            Guid orderId,
            CancellationToken cancellationToken);
    }
}
