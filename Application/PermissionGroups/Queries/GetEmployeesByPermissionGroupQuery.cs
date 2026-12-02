using Application.DTOs;
using Application.PermissionGroups.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.PermissionGroups.Queries
{
    public class GetEmployeesByPermissionGroupQuery : IRequest<List<EmployeeDto>>
    {
        public Guid PermissionGroupId { get; set; }
    }

    public class GetEmployeesByPermissionGroupQueryHandler : IRequestHandler<GetEmployeesByPermissionGroupQuery, List<EmployeeDto>>
    {
        private readonly IPermissionGroupReadService _permissionGroupReadService;
        private readonly IWorkContext _workContext;

        public GetEmployeesByPermissionGroupQueryHandler(
            IPermissionGroupReadService permissionGroupReadService,
            IWorkContext workContext)
        {
            _permissionGroupReadService = permissionGroupReadService;
            _workContext = workContext;
        }

        public async Task<List<EmployeeDto>> Handle(GetEmployeesByPermissionGroupQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: app token phải mang company.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            // Cross-company → null, coi như không tồn tại.
            var employees = await _permissionGroupReadService.GetEmployeesByPermissionGroupAsync(
                companyId.Value,
                request.PermissionGroupId,
                cancellationToken);

            if (employees == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền", "PERMISSION_GROUP_NOT_FOUND");

            return employees;
        }
    }
}
