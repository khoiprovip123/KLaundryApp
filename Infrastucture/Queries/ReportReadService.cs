using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Reports.Abstractions;
using Domain.Constants;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class ReportReadService : IReportReadService
    {
        private readonly LaundryDbContext _dbContext;

        public ReportReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<RevenueReportDto> GetRevenueReportAsync(
            DateTime dateFrom,
            DateTime dateTo,
            bool includeByService,
            bool includeByCustomer,
            bool includeDailyDetails,
            CancellationToken cancellationToken)
        {
            var report = new RevenueReportDto
            {
                DateFrom = dateFrom,
                DateTo = dateTo
            };

            var from = dateFrom.AbsoluteBeginOfDate();
            var toExclusive = dateTo.AddDays(1).AbsoluteBeginOfDate();

            // Nguồn doanh thu: đơn hàng trong kỳ. Tenant filter (global query filter)
            // áp ngay trên câu query trước khi group/sum để không lọt dữ liệu company khác.
            var orders = _dbContext.Orders
                .AsNoTracking()
                .Where(o => o.DateCreated >= from && o.DateCreated < toExclusive);

            report.TotalOrders = await orders.CountAsync(cancellationToken);
            report.TotalRevenue = await orders.SumAsync(o => (decimal?)o.TotalPrice, cancellationToken) ?? 0m;
            report.TotalDiscount = await orders.SumAsync(o => (decimal?)o.DiscountAmount, cancellationToken) ?? 0m;
            report.TotalNetRevenue = report.TotalRevenue - report.TotalDiscount;
            // Tiền đã thu của các đơn trong kỳ (allocations active). Chỉ có nguồn này — hệ thống
            // chưa có nghiệp vụ tiền ứng trước/đặt cọc riêng nên không thể đếm trùng.
            report.TotalCollected = await orders.SumAsync(o => (decimal?)o.PaidAmount, cancellationToken) ?? 0m;
            report.TotalRefunded = await orders.SumAsync(o => (decimal?)o.RefundedAmount, cancellationToken) ?? 0m;
            // ponytail: chưa có trạng thái Cancelled trên Order nên mọi đơn đều tính doanh thu;
            // khi thêm huỷ đơn (go-live-plan Phase 1) phải loại ở Where này.
            report.TotalDebt = await orders.SumAsync(o => (decimal?)o.Residual, cancellationToken) ?? 0m;

            if (includeByService)
            {
                // Doanh thu theo dịch vụ lấy từ OrderItem, join qua đơn hàng trong kỳ.
                report.RevenueByService = await orders
                    .SelectMany(o => o.OrderItems)
                    .GroupBy(i => new { i.ServiceId, i.ServiceName })
                    .Select(g => new RevenueByServiceDto
                    {
                        ServiceId = g.Key.ServiceId,
                        ServiceName = g.Key.ServiceName,
                        Revenue = g.Sum(i => i.TotalPrice),
                        Quantity = g.Sum(i => i.Quantity),
                        OrderCount = g.Select(i => i.OrderId).Distinct().Count()
                    })
                    .OrderByDescending(x => x.Revenue)
                    .ToListAsync(cancellationToken);
            }

            if (includeByCustomer)
            {
                // Doanh thu theo khách hàng. Đơn lẻ (PartnerId null) gom vào Guid.Empty
                // để tổng theo khách vẫn khớp với TotalRevenue.
                report.RevenueByCustomer = await orders
                    .Select(o => new
                    {
                        o.PartnerId,
                        PartnerName = o.Partner != null ? o.Partner.Name : null,
                        PartnerDisplayName = o.Partner != null ? o.Partner.DisplayName : null,
                        o.TotalPrice,
                        o.PaidAmount,
                        o.Residual
                    })
                    .GroupBy(x => new { x.PartnerId, x.PartnerName, x.PartnerDisplayName })
                    .Select(g => new RevenueByCustomerDto
                    {
                        PartnerId = g.Key.PartnerId ?? Guid.Empty,
                        PartnerName = g.Key.PartnerName,
                        PartnerDisplayName = g.Key.PartnerDisplayName,
                        Revenue = g.Sum(x => x.TotalPrice),
                        PaidAmount = g.Sum(x => x.PaidAmount),
                        DebtAmount = g.Sum(x => x.Residual),
                        OrderCount = g.Count()
                    })
                    .OrderByDescending(x => x.Revenue)
                    .ToListAsync(cancellationToken);
            }

            if (includeDailyDetails)
            {
                report.DailyDetails = await orders
                    .GroupBy(o => o.DateCreated.Date)
                    .Select(g => new DailyRevenueDetailDto
                    {
                        Date = g.Key,
                        Revenue = g.Sum(o => o.TotalPrice),
                        DiscountAmount = g.Sum(o => o.DiscountAmount),
                        NetRevenue = g.Sum(o => o.TotalPrice) - g.Sum(o => o.DiscountAmount),
                        PaidAmount = g.Sum(o => o.PaidAmount),
                        OrderCount = g.Count(),
                        PaidOrders = g.Count(o => o.Residual <= 0),
                        DebtOrders = g.Count(o => o.Residual > 0)
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync(cancellationToken);
            }

            return report;
        }

        public async Task<List<DailyCashflowDto>> GetDailyCashflowAsync(
            DateTime dateFrom,
            DateTime dateTo,
            CancellationToken cancellationToken)
        {
            var from = dateFrom.AbsoluteBeginOfDate();
            var toExclusive = dateTo.AddDays(1).AbsoluteBeginOfDate();
            var active = FinanceEntryStatus.Active;

            // Cùng 4 nguồn tiền với sổ thu/chi (FinanceReadService), group theo ngày.
            // Thu = thanh toán đơn + thu khác; Chi = khoản chi + hoàn tiền (khớp NetFlow).
            var incomeRows = await _dbContext.Payments.AsNoTracking()
                .Where(p => p.Status == active && p.PaymentDate >= from && p.PaymentDate < toExclusive)
                .GroupBy(p => (p.PaymentDate ?? p.DateCreated).Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(p => p.Amount) })
                .ToListAsync(cancellationToken);

            var otherIncomeRows = await _dbContext.OtherIncomes.AsNoTracking()
                .Where(i => i.Status == active && i.IncomeDate >= from && i.IncomeDate < toExclusive)
                .GroupBy(i => i.IncomeDate.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(i => i.Amount) })
                .ToListAsync(cancellationToken);

            var expenseRows = await _dbContext.Expenses.AsNoTracking()
                .Where(e => e.Status == active && e.ExpenseDate >= from && e.ExpenseDate < toExclusive)
                .GroupBy(e => e.ExpenseDate.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(e => e.Amount) })
                .ToListAsync(cancellationToken);

            var refundRows = await _dbContext.Refunds.AsNoTracking()
                .Where(r => r.Status == active && r.RefundDate >= from && r.RefundDate < toExclusive)
                .GroupBy(r => (r.RefundDate ?? r.DateCreated).Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(r => r.Amount) })
                .ToListAsync(cancellationToken);

            var map = new Dictionary<DateTime, DailyCashflowDto>();
            void Add(DateTime date, decimal income, decimal expense)
            {
                if (!map.TryGetValue(date, out var dto))
                    map[date] = dto = new DailyCashflowDto { Date = date };
                dto.Income += income;
                dto.Expense += expense;
            }

            foreach (var r in incomeRows) Add(r.Date, r.Total, 0m);
            foreach (var r in otherIncomeRows) Add(r.Date, r.Total, 0m);
            foreach (var r in expenseRows) Add(r.Date, 0m, r.Total);
            foreach (var r in refundRows) Add(r.Date, 0m, r.Total);

            return map.OrderBy(x => x.Key).Select(x => x.Value).ToList();
        }
    }
}
