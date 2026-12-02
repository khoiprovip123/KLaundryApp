using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Reports.Abstractions
{
    /// <summary>
    /// Đọc báo cáo doanh thu từ tầng hạ tầng.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IReportReadService
    {
        Task<RevenueReportDto> GetRevenueReportAsync(
            DateTime dateFrom,
            DateTime dateTo,
            bool includeByService,
            bool includeByCustomer,
            bool includeDailyDetails,
            CancellationToken cancellationToken);
    }
}
