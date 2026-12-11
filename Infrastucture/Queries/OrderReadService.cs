using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Orders.Abstractions;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class OrderReadService : IOrderReadService
    {
        private readonly LaundryDbContext _dbContext;

        public OrderReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<OrderDto>> GetOrdersAsync(
            int limit,
            int offset,
            Guid? partnerId,
            string? search,
            string? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken)
        {
            var orders = _dbContext.Orders
                .AsNoTracking();

            // Lọc theo PartnerId
            if (partnerId.HasValue)
            {
                orders = orders.Where(o => o.PartnerId == partnerId);
            }

            // Lọc theo Status
            if (!string.IsNullOrWhiteSpace(status))
            {
                orders = orders.Where(o => o.Status == status);
            }

            // Lọc theo DateFrom (từ đầu ngày)
            if (dateFrom.HasValue)
            {
                var from = dateFrom.Value.AbsoluteBeginOfDate();
                orders = orders.Where(o => o.DateCreated >= from);
            }

            // Lọc theo DateTo (đến cuối ngày - bao gồm cả ngày đó)
            if (dateTo.HasValue)
            {
                var dateToEnd = dateTo.Value.AbsoluteBeginOfDate().AddDays(1);
                orders = orders.Where(o => o.DateCreated < dateToEnd);
            }

            // Tìm kiếm theo Code hoặc Partner Name/Ref
            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();
                orders = orders.Where(o =>
                    (o.Code != null && o.Code.ToLower().Contains(kw)) ||
                    (o.Partner != null && o.Partner.Name != null && o.Partner.Name.ToLower().Contains(kw)) ||
                    (o.Partner != null && o.Partner.Ref != null && o.Partner.Ref.ToLower().Contains(kw)));
            }

            var totalItems = await orders.CountAsync(cancellationToken);

            // Projection thẳng sang DTO (dùng navigation trong Select) để tránh N+1.
            var orderDtos = await orders
                .OrderByDescending(o => o.DateCreated)
                .Skip(offset)
                .Take(limit)
                .Select(o => new OrderDto
                {
                    Id = o.Id,
                    CompanyId = o.CompanyId ?? Guid.Empty,
                    Code = o.Code,
                    PartnerId = o.PartnerId,
                    PartnerName = o.Partner != null ? o.Partner.Name : string.Empty,
                    PartnerRef = o.Partner != null ? o.Partner.Ref : string.Empty,
                    PartnerDisplayName = o.Partner != null ? o.Partner.DisplayName : string.Empty,
                    PartnerPhone = o.Partner != null ? o.Partner.Phone : string.Empty,
                    TotalAmount = o.TotalPrice,
                    PaidAmount = o.PaidAmount,
                    DiscountAmount = o.DiscountAmount,
                    RefundedAmount = o.RefundedAmount,
                    RemainingAmount = o.Residual,
                    Status = o.Status ?? string.Empty,
                    PaymentStatus = o.PaymentStatus ?? string.Empty,
                    Notes = o.Notes ?? string.Empty,
                    DateCreated = o.DateCreated,
                    OrderItemCount = o.OrderItems!.Count,
                    UnweighedItemCount = o.OrderItems!.Count(oi => oi.IsWeightBased && (oi.WeightInKg ?? 0) <= 0),
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<OrderDto>(totalItems, offset, limit)
            {
                Items = orderDtos,
            };
        }

        public async Task<OrderDto?> GetOrderByIdAsync(
            Guid orderId,
            CancellationToken cancellationToken)
        {
            // Global filter đã loại đơn khác company → chỉ còn nhánh "không tồn tại".
            return await _dbContext.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => new OrderDto
                {
                    Id = o.Id,
                    CompanyId = o.CompanyId ?? Guid.Empty,
                    Code = o.Code,
                    PartnerId = o.PartnerId,
                    PartnerName = o.Partner != null ? o.Partner.Name : string.Empty,
                    PartnerRef = o.Partner != null ? o.Partner.Ref : string.Empty,
                    PartnerDisplayName = o.Partner != null ? (o.Partner.DisplayName ?? string.Empty) : string.Empty,
                    PartnerPhone = o.Partner != null ? o.Partner.Phone : string.Empty,
                    TotalAmount = o.TotalPrice,
                    PaidAmount = o.PaidAmount,
                    DiscountAmount = o.DiscountAmount,
                    RefundedAmount = o.RefundedAmount,
                    RemainingAmount = o.Residual,
                    Status = o.Status ?? string.Empty,
                    PaymentStatus = o.PaymentStatus ?? string.Empty,
                    Notes = o.Notes ?? string.Empty,
                    DateCreated = o.DateCreated,
                    DateUpdated = o.LastUpdated,
                    OrderItems = o.OrderItems!.Select(oi => new OrderItemDto
                    {
                        Id = oi.Id,
                        OrderId = oi.OrderId,
                        ServiceId = oi.ServiceId,
                        ServiceName = oi.ServiceName,
                        ServiceCode = oi.Service.DefaultCode,
                        Quantity = oi.Quantity,
                        UnitPrice = oi.UnitPrice,
                        TotalPrice = oi.TotalPrice,
                        UnitOfMeasure = oi.UnitOfMeasure,
                        WeightInKg = oi.WeightInKg,
                        IsWeightBased = oi.IsWeightBased,
                        MinimumWeight = oi.Service.MinimumWeight,
                        MinimumPrice = oi.Service.MinimumPrice,
                    }).ToList(),
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<OrderPrintDto?> GetOrderPrintDataAsync(
            Guid orderId,
            CancellationToken cancellationToken)
        {
            // Global filter đã loại đơn khác company → chỉ còn nhánh "không tồn tại".
            var data = await _dbContext.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => new OrderPrintDto
                {
                    OrderId = o.Id,
                    OrderCode = o.Code ?? string.Empty,
                    OrderDate = o.DateCreated,
                    PartnerName = o.Partner != null ? o.Partner.Name : string.Empty,
                    PartnerDisplayName = o.Partner != null ? (o.Partner.DisplayName ?? o.Partner.Name ?? string.Empty) : string.Empty,
                    PartnerPhone = o.Partner != null ? o.Partner.Phone : string.Empty,
                    PartnerAddress = o.AddressText ?? (o.Partner != null ? o.Partner.Address : null) ?? string.Empty,
                    CompanyName = o.Company != null ? o.Company.CompanyName : string.Empty,
                    CompanyPhone = o.Company != null ? o.Company.Phone : string.Empty,
                    CompanyAddress = string.Empty, // Company chưa có field địa chỉ
                    Items = o.OrderItems!.Select(oi => new OrderItemPrintDto
                    {
                        ServiceName = oi.ServiceName ?? string.Empty,
                        Quantity = oi.Quantity,
                        UnitOfMeasure = oi.UnitOfMeasure ?? "kg",
                        UnitPrice = oi.UnitPrice,
                        TotalPrice = oi.TotalPrice,
                    }).ToList(),
                    // Giữ công thức GetOrderPrintQuery: total = Sum(TotalPrice), paid = Sum(AmountAllocated)
                    TotalAmount = o.OrderItems!.Sum(oi => oi.TotalPrice),
                    PaidAmount = o.PaymentOrders.Sum(po => po.AmountAllocated),
                    Status = o.Status ?? string.Empty,
                    PaymentStatus = o.PaymentStatus ?? string.Empty,
                    Notes = o.Notes ?? string.Empty,
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (data != null)
            {
                data.RemainingAmount = data.TotalAmount - data.PaidAmount;
            }

            return data;
        }
    }
}
