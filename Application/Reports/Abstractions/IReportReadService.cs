using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Reports.Abstractions
{
    /// <summary>
    /// Đọc báo cáo doanh thu từ tầng hạ tầng.
    /// Mọi truy vấn luôn lọc theo companyId để đảm bảo cách ly tenant.
    /// </summary>
    public interface IReportReadService
    {
        Task<RevenueReportDto> GetRevenueReportAsync(
            Guid companyId,
            DateTime dateFrom,
            DateTime dateTo,
            bool includeByService,
            bool includeByCustomer,
            bool includeDailyDetails,
            CancellationToken cancellationToken);
    }
}
