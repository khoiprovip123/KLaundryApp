using Application.DTOs;
using Application.Employees.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Employees.Queries
{
    public class GetEmployeeByIdQuery : IRequest<EmployeeDto>
    {
        public string Id { get; set; }
    }

    public class GetEmployeeByIdQueryHandler : IRequestHandler<GetEmployeeByIdQuery, EmployeeDto>
    {
        private readonly IEmployeeReadService _employeeReadService;
        private readonly IWorkContext _workContext;

        public GetEmployeeByIdQueryHandler(IEmployeeReadService employeeReadService, IWorkContext workContext)
        {
            _employeeReadService = employeeReadService;
            _workContext = workContext;
        }

        public async Task<EmployeeDto> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: app token phải mang company.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            // Cross-company → null (coi như không tồn tại), không lộ dữ liệu tenant khác.
            var employee = await _employeeReadService.GetEmployeeByIdAsync(
                companyId.Value,
                request.Id,
                cancellationToken);

            if (employee == null)
                throw new UserFriendlyException("Không tìm thấy nhân viên", "EMPLOYEE_NOT_FOUND");

            return employee;
        }
    }
}
