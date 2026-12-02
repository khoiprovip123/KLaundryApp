using Application.DTOs;
using Application.Employees.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Employees.Queries
{
    public class GetPageEmployeeQuery : IRequest<PagedResult<EmployeeDto>>
    {
        public int Limit { get; set; } = 10;
        public int Offset { get; set; } = 0;

        // Giữ cho API contract; handler bỏ qua và dùng CompanyId từ work context.
        public Guid? CompanyId { get; set; }

        public string? Search { get; set; }
    }

    public class GetPageEmployeeQueryHandler : IRequestHandler<GetPageEmployeeQuery, PagedResult<EmployeeDto>>
    {
        private readonly IEmployeeReadService _employeeReadService;
        private readonly IWorkContext _workContext;

        public GetPageEmployeeQueryHandler(IEmployeeReadService employeeReadService, IWorkContext workContext)
        {
            _employeeReadService = employeeReadService;
            _workContext = workContext;
        }

        public async Task<PagedResult<EmployeeDto>> Handle(GetPageEmployeeQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: app token phải mang company; không tin CompanyId do client gửi lên.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _employeeReadService.GetEmployeesAsync(
                companyId.Value,
                request.Limit,
                request.Offset,
                request.Search,
                cancellationToken);
        }
    }
}
