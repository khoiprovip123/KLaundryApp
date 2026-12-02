using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using MediatR;

namespace Application.Dashboard.Queries
{
    public class GetRevenueForTheDayQuery : IRequest<object>
    {
        // ponytail: giữ property để không đổi route/model-binding; giá trị bị bỏ qua,
        // company luôn lấy từ global query filter.
        public Guid CompanyId { get; set; }
    }

    public class GetRevenueForTheDayQueryHandler : IRequestHandler<GetRevenueForTheDayQuery, object>
    {
        private readonly IDashboardReadService _dashboardReadService;

        public GetRevenueForTheDayQueryHandler(
            IDashboardReadService dashboardReadService)
        {
            _dashboardReadService = dashboardReadService;
        }

        public async Task<object> Handle(GetRevenueForTheDayQuery request, CancellationToken cancellationToken)
        {
            // Cách ly tenant do global query filter; không có company context => doanh thu = 0.
            return await _dashboardReadService.GetRevenueForTheDayAsync(cancellationToken);
        }
    }
}
