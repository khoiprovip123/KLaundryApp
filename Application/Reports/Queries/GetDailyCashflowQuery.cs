using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Reports.Abstractions;
using MediatR;

namespace Application.Reports.Queries
{
    public class GetDailyCashflowQuery : IRequest<List<DailyCashflowDto>>
    {
        public Guid CompanyId { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
    }

    public class GetDailyCashflowQueryHandler : IRequestHandler<GetDailyCashflowQuery, List<DailyCashflowDto>>
    {
        private readonly IReportReadService _reportReadService;

        public GetDailyCashflowQueryHandler(IReportReadService reportReadService)
        {
            _reportReadService = reportReadService;
        }

        public async Task<List<DailyCashflowDto>> Handle(GetDailyCashflowQuery request, CancellationToken cancellationToken)
        {
            var dateFrom = (request.DateFrom == default ? DateTime.UtcNow.Date : request.DateFrom).Date;
            var dateTo = (request.DateTo == default ? DateTime.UtcNow.Date : request.DateTo).Date;
            if (dateTo < dateFrom)
                (dateFrom, dateTo) = (dateTo, dateFrom);

            // Tenant cách ly bằng global query filter của DbContext.
            return await _reportReadService.GetDailyCashflowAsync(dateFrom, dateTo, cancellationToken);
        }
    }
}
