using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Dashboard.Abstractions
{
    /// <summary>
    /// Đọc số liệu dashboard từ tầng hạ tầng.
    /// Mọi truy vấn luôn lọc theo companyId để đảm bảo cách ly tenant.
    /// </summary>
    public interface IDashboardReadService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync(
            Guid companyId,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        Task<object> GetCountOrdersTodayByStatusAsync(
            Guid companyId,
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        Task<object> GetRevenueForTheDayAsync(
            Guid companyId,
            CancellationToken cancellationToken);
    }
}
