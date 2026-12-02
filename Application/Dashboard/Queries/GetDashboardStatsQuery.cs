using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using Application.DTOs;
using MediatR;

namespace Application.Dashboard.Queries
{
    public class GetDashboardStatsQuery : IRequest<DashboardStatsDto>
    {
        public Guid CompanyId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
    }

    public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, DashboardStatsDto>
    {
        private readonly IDashboardReadService _dashboardReadService;

        public GetDashboardStatsQueryHandler(
            IDashboardReadService dashboardReadService)
        {
            _dashboardReadService = dashboardReadService;
        }

        public async Task<DashboardStatsDto> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
        {
            // Cách ly tenant do global query filter; không có company context => DTO rỗng.
            return await _dashboardReadService.GetDashboardStatsAsync(
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
