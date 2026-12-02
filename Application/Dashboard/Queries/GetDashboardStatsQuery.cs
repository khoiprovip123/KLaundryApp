using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using Application.DTOs;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public GetDashboardStatsQueryHandler(
            IDashboardReadService dashboardReadService,
            IWorkContext workContext)
        {
            _dashboardReadService = dashboardReadService;
            _workContext = workContext;
        }

        public async Task<DashboardStatsDto> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: không có company trong token thì trả DTO rỗng.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                return new DashboardStatsDto();

            // Luôn dùng CompanyId từ token, bỏ qua request.CompanyId (không tin client).
            return await _dashboardReadService.GetDashboardStatsAsync(
                companyId.Value,
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
