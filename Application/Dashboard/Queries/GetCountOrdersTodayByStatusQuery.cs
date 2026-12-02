using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Dashboard.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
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
        private readonly IWorkContext _workContext;

        public GetCountOrdersTodayByStatusQueryHandler(
            IDashboardReadService dashboardReadService,
            IWorkContext workContext)
        {
            _dashboardReadService = dashboardReadService;
            _workContext = workContext;
        }

        public async Task<object> Handle(GetCountOrdersTodayByStatusQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
            {
                throw new UserFriendlyException("Không tìm thấy chi nhánh của người dùng");
            }

            // Luôn dùng CompanyId từ token, bỏ qua request.CompanyId (không tin client).
            return await _dashboardReadService.GetCountOrdersTodayByStatusAsync(
                companyId.Value,
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
