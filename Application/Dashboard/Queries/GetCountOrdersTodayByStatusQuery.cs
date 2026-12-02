using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using MediatR;

namespace Application.Dashboard.Queries
{
    public class GetCountOrdersTodayByStatusQuery : IRequest<object>
    {
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public Guid? CompanyId { get; set; }
    }

    public class GetCountOrdersTodayByStatusQueryHandler : IRequestHandler<GetCountOrdersTodayByStatusQuery, object>
    {
        private readonly IDashboardReadService _dashboardReadService;

        public GetCountOrdersTodayByStatusQueryHandler(
            IDashboardReadService dashboardReadService)
        {
            _dashboardReadService = dashboardReadService;
        }

        public async Task<object> Handle(GetCountOrdersTodayByStatusQuery request, CancellationToken cancellationToken)
        {
            // Cách ly tenant do global query filter; không có company context => mọi status = 0.
            return await _dashboardReadService.GetCountOrdersTodayByStatusAsync(
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
