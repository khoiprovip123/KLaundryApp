using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Orders.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu đơn hàng (query + projection DTO) từ tầng hạ tầng.
    /// Cách ly tenant do global query filter của DbContext đảm bảo (fail-closed).
    /// </summary>
    public interface IOrderReadService
    {
        Task<PagedResult<OrderDto>> GetOrdersAsync(
            int limit,
            int offset,
            Guid? partnerId,
            string? search,
            string? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        Task<OrderDto?> GetOrderByIdAsync(
            Guid orderId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Dữ liệu in đơn hàng: Order + Items + PaymentOrders + Partner + Company.
        /// total/paid/remaining giữ công thức của GetOrderPrintQuery
        /// (total = Sum(item.TotalPrice), paid = Sum(PaymentOrder.AmountAllocated)).
        /// Trả null cho cả "không tồn tại" và "khác company" (không lộ tồn tại cross-tenant).
        /// </summary>
        Task<OrderPrintDto?> GetOrderPrintDataAsync(
            Guid orderId,
            CancellationToken cancellationToken);
    }
}
