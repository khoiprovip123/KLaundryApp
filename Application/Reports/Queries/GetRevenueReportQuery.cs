using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Reports.Abstractions;
using MediatR;

namespace Application.Reports.Queries
{
    public class GetRevenueReportQuery : IRequest<RevenueReportDto>
    {
        public Guid CompanyId { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public bool IncludeByService { get; set; } = true;
        public bool IncludeByCustomer { get; set; } = true;
        public bool IncludeDailyDetails { get; set; } = true;
    }

    public class GetRevenueReportQueryHandler : IRequestHandler<GetRevenueReportQuery, RevenueReportDto>
    {
        private readonly IReportReadService _reportReadService;

        public GetRevenueReportQueryHandler(
            IReportReadService reportReadService)
        {
            _reportReadService = reportReadService;
        }

        public async Task<RevenueReportDto> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken)
        {
            // Khoảng ngày: mặc định hôm nay nếu client không truyền; đảm bảo from <= to.
            var dateFrom = (request.DateFrom == default ? DateTime.UtcNow.Date : request.DateFrom).Date;
            var dateTo = (request.DateTo == default ? DateTime.UtcNow.Date : request.DateTo).Date;
            if (dateTo < dateFrom)
                (dateFrom, dateTo) = (dateTo, dateFrom);

            // Cách ly tenant do global query filter; không có company context => báo cáo rỗng.
            return await _reportReadService.GetRevenueReportAsync(
                dateFrom,
                dateTo,
                request.IncludeByService,
                request.IncludeByCustomer,
                request.IncludeDailyDetails,
                cancellationToken);
        }
    }
}
