using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using Application.DTOs;
using Domain.Constants;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class DashboardReadService : IDashboardReadService
    {
        private readonly LaundryDbContext _dbContext;

        public DashboardReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<DashboardStatsDto> GetDashboardStatsAsync(
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken)
        {
            var stats = new DashboardStatsDto();

            // Timestamp lưu UTC (BaseEntity) nên "hôm nay"/biên ngày cũng tính theo UTC.
            // ponytail: ngày nghiệp vụ = ngày UTC; nếu cần ngày theo timezone cửa hàng,
            // thêm BusinessTimezone config và quy đổi biên tại đây.
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            // Tuần bắt đầu thứ Hai (ISO).
            var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var yearStart = new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var rangeStart = weekStart < yearStart ? weekStart : yearStart;

            // Một lượt query: gom đơn theo ngày cho toàn bộ khoảng (tuần/tháng/năm).
            // Doanh thu = tổng giá trị đơn (TotalPrice), không phải số tiền đã thu;
            // phần đã thu/công nợ nằm ở các trường riêng.
            var daily = await _dbContext.Orders
                .AsNoTracking()
                .Where(o => o.DateCreated >= rangeStart && o.DateCreated < tomorrow)
                .GroupBy(o => o.DateCreated.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Sum(x => x.TotalPrice),
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken);

            var todayRow = daily.FirstOrDefault(d => d.Date == today);
            stats.TodayRevenue = todayRow?.Revenue ?? 0m;
            stats.TodayOrders = todayRow?.Count ?? 0;

            stats.WeekRevenue = daily.Where(d => d.Date >= weekStart).Sum(d => d.Revenue);
            stats.WeekOrders = daily.Where(d => d.Date >= weekStart).Sum(d => d.Count);
            stats.MonthRevenue = daily.Where(d => d.Date >= monthStart).Sum(d => d.Revenue);
            stats.MonthOrders = daily.Where(d => d.Date >= monthStart).Sum(d => d.Count);
            stats.YearRevenue = daily.Where(d => d.Date >= yearStart).Sum(d => d.Revenue);
            stats.YearOrders = daily.Where(d => d.Date >= yearStart).Sum(d => d.Count);

            // Doanh thu 7 ngày gần nhất (điền 0 cho ngày không có đơn).
            var dailyLookup = daily.ToDictionary(d => d.Date);
            stats.DailyRevenues = Enumerable.Range(0, 7)
                .Select(i => today.AddDays(i - 6))
                .Select(d => new DailyRevenueDto
                {
                    Date = d,
                    Revenue = dailyLookup.TryGetValue(d, out var row) ? row.Revenue : 0m,
                    OrderCount = dailyLookup.TryGetValue(d, out var row2) ? row2.Count : 0
                })
                .ToList();

            // Các số liệu theo trạng thái/công nợ/top khách dùng khoảng ngày tuỳ chọn
            // (mặc định toàn bộ thời gian nếu client không truyền).
            var statusQuery = _dbContext.Orders
                .AsNoTracking();
            if (dateFrom.HasValue)
            {
                var dFrom = dateFrom.Value.AbsoluteBeginOfDate();
                statusQuery = statusQuery.Where(o => o.DateCreated >= dFrom);
            }
            if (dateTo.HasValue)
            {
                var dToExclusive = dateTo.Value.AbsoluteBeginOfDate().AddDays(1);
                statusQuery = statusQuery.Where(o => o.DateCreated < dToExclusive);
            }

            var statusCounts = await statusQuery
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status ?? string.Empty, x => x.Count, cancellationToken);

            stats.ReceivedOrders = statusCounts.GetValueOrDefault(OrderStatus.Received);
            stats.ProcessingOrders = statusCounts.GetValueOrDefault(OrderStatus.Processing);
            stats.CompletedOrders = statusCounts.GetValueOrDefault(OrderStatus.Completed);
            stats.DeliveredOrders = statusCounts.GetValueOrDefault(OrderStatus.Delivered);

            // Công nợ = tổng Residual còn lại của các đơn chưa thanh toán đủ.
            stats.TotalDebt = await statusQuery
                .Where(o => o.Residual > 0)
                .SumAsync(o => (decimal?)o.Residual, cancellationToken) ?? 0m;
            stats.DebtOrders = await statusQuery.CountAsync(o => o.Residual > 0, cancellationToken);

            // Top 5 khách theo doanh thu.
            stats.TopCustomers = await statusQuery
                .Where(o => o.PartnerId != null)
                .Select(o => new
                {
                    o.PartnerId,
                    PartnerName = o.Partner != null ? o.Partner.Name : null,
                    PartnerDisplayName = o.Partner != null ? o.Partner.DisplayName : null,
                    o.TotalPrice
                })
                .GroupBy(x => new { x.PartnerId, x.PartnerName, x.PartnerDisplayName })
                .Select(g => new TopCustomerDto
                {
                    PartnerId = g.Key.PartnerId ?? Guid.Empty,
                    PartnerName = g.Key.PartnerName,
                    PartnerDisplayName = g.Key.PartnerDisplayName,
                    TotalRevenue = g.Sum(x => x.TotalPrice),
                    OrderCount = g.Count()
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Take(5)
                .ToListAsync(cancellationToken);

            // Order không có ngày hẹn trả/giao nên chưa có nguồn xác định đơn quá hạn.
            // ponytail: để 0; khi thêm field DueDate/ExpectedReturnTime thì tính tại đây.
            stats.OverdueOrders = 0;

            return stats;
        }

        public async Task<object> GetCountOrdersTodayByStatusAsync(
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken)
        {
            var query = _dbContext.Orders
                .AsNoTracking();

            if (dateFrom.HasValue)
                query = query.Where(x => x.DateCreated >= dateFrom.Value.AbsoluteBeginOfDate());

            if (dateTo.HasValue)
                query = query.Where(x => x.DateCreated <= dateTo.Value.AbsoluteEndOfDate());

            var data = await query.GroupBy(x => x.Status).Select(x => new
            {
                Status = x.Key!,
                Count = x.Count()
            }).ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

            var allStatuses = new[]
            {
                OrderStatus.Received,
                OrderStatus.Processing,
                OrderStatus.Completed,
                OrderStatus.Delivered
            };

            var result = allStatuses.Select(s => new
            {
                Status = s,
                Count = data.TryGetValue(s, out var total) ? total : 0
            }).ToList();

            return result;
        }

        public async Task<object> GetRevenueForTheDayAsync(
            CancellationToken cancellationToken)
        {
            var today = DateTime.UtcNow.Date;

            var revenue = await _dbContext.Set<PaymentOrder>()
                .AsNoTracking()
                .Where(x => x.DateCreated >= today.AbsoluteBeginOfDate()
                            && x.DateCreated < today.AbsoluteEndOfDate())
                .SumAsync(x => x.AmountAllocated, cancellationToken);

            return new { RevenueToDay = revenue };
        }
    }
}
