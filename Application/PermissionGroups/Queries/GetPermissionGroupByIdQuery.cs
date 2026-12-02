using Application.DTOs;
using Application.PermissionGroups.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.PermissionGroups.Queries
{
    public class GetPermissionGroupByIdQuery : IRequest<PermissionGroupDto>
    {
        public Guid Id { get; set; }
        public bool IncludeEmployees { get; set; } = true; // Mặc định include employees
    }

    public class GetPermissionGroupByIdQueryHandler : IRequestHandler<GetPermissionGroupByIdQuery, PermissionGroupDto>
    {
        private readonly IPermissionGroupReadService _permissionGroupReadService;
        private readonly IWorkContext _workContext;

        public GetPermissionGroupByIdQueryHandler(
            IPermissionGroupReadService permissionGroupReadService,
            IWorkContext workContext)
        {
            _permissionGroupReadService = permissionGroupReadService;
            _workContext = workContext;
        }

        public async Task<PermissionGroupDto> Handle(GetPermissionGroupByIdQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: app token phải mang company.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            // Cross-company → null, coi như không tồn tại.
            var permissionGroup = await _permissionGroupReadService.GetPermissionGroupByIdAsync(
                companyId.Value,
                request.Id,
                request.IncludeEmployees,
                cancellationToken);

            if (permissionGroup == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền", "PERMISSION_GROUP_NOT_FOUND");

            return permissionGroup;
        }
    }
}
