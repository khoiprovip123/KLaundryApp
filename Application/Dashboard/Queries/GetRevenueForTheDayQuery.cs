using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using Domain.Interfaces;
using MediatR;

namespace Application.Dashboard.Queries
{
    public class GetRevenueForTheDayQuery : IRequest<object>
    {
        // ponytail: giữ property để không đổi route/model-binding; giá trị bị bỏ qua,
        // company luôn lấy từ token (không tin client).
        public Guid CompanyId { get; set; }
    }

    public class GetRevenueForTheDayQueryHandler : IRequestHandler<GetRevenueForTheDayQuery, object>
    {
        private readonly IDashboardReadService _dashboardReadService;
        private readonly IWorkContext _workContext;

        public GetRevenueForTheDayQueryHandler(
            IDashboardReadService dashboardReadService,
            IWorkContext workContext)
        {
            _dashboardReadService = dashboardReadService;
            _workContext = workContext;
        }

        public async Task<object> Handle(GetRevenueForTheDayQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: không có company trong token thì doanh thu = 0.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                return new { RevenueToDay = 0m };

            return await _dashboardReadService.GetRevenueForTheDayAsync(
                companyId.Value,
                cancellationToken);
        }
    }
}
