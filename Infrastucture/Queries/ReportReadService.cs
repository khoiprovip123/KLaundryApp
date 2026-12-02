using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Reports.Abstractions;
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
            Guid companyId,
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

            // Nguồn doanh thu: đơn hàng trong kỳ. Tenant filter áp ngay trên câu query
            // trước khi group/sum để không lọt dữ liệu company khác.
            var orders = _dbContext.Orders
                .AsNoTracking()
                .Where(o => o.CompanyId == companyId && o.DateCreated >= from && o.DateCreated < toExclusive);

            report.TotalOrders = await orders.CountAsync(cancellationToken);
            report.TotalRevenue = await orders.SumAsync(o => (decimal?)o.TotalPrice, cancellationToken) ?? 0m;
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
                        OrderCount = g.Count(),
                        PaidOrders = g.Count(o => o.Residual <= 0),
                        DebtOrders = g.Count(o => o.Residual > 0)
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync(cancellationToken);
            }

            return report;
        }
    }
}
