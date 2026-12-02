using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Dashboard.Abstractions
{
    /// <summary>
    /// Đọc số liệu dashboard từ tầng hạ tầng.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IDashboardReadService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync(
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        Task<object> GetCountOrdersTodayByStatusAsync(
            DateTime? dateFrom,
            DateTime? dateTo,
            CancellationToken cancellationToken);

        Task<object> GetRevenueForTheDayAsync(
            CancellationToken cancellationToken);
    }
}
