using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Reports.Abstractions;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public GetRevenueReportQueryHandler(
            IReportReadService reportReadService,
            IWorkContext workContext)
        {
            _reportReadService = reportReadService;
            _workContext = workContext;
        }

        public async Task<RevenueReportDto> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken)
        {
            // Khoảng ngày: mặc định hôm nay nếu client không truyền; đảm bảo from <= to.
            var dateFrom = (request.DateFrom == default ? DateTime.Today : request.DateFrom).Date;
            var dateTo = (request.DateTo == default ? DateTime.Today : request.DateTo).Date;
            if (dateTo < dateFrom)
                (dateFrom, dateTo) = (dateTo, dateFrom);

            var report = new RevenueReportDto
            {
                DateFrom = dateFrom,
                DateTo = dateTo
            };

            // Fail-closed: không có company trong token thì không trả dữ liệu.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                return report;

            // Luôn dùng CompanyId từ token, bỏ qua request.CompanyId (không tin client).
            return await _reportReadService.GetRevenueReportAsync(
                companyId.Value,
                dateFrom,
                dateTo,
                request.IncludeByService,
                request.IncludeByCustomer,
                request.IncludeDailyDetails,
                cancellationToken);
        }
    }
}
