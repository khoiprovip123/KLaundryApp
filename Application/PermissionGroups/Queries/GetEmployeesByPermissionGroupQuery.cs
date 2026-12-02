using Application.DTOs;
using Application.PermissionGroups.Abstractions;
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

        public GetEmployeesByPermissionGroupQueryHandler(
            IPermissionGroupReadService permissionGroupReadService)
        {
            _permissionGroupReadService = permissionGroupReadService;
        }

        public async Task<List<EmployeeDto>> Handle(GetEmployeesByPermissionGroupQuery request, CancellationToken cancellationToken)
        {
            // Global query filter đảm bảo nhóm khác company → null, coi như không tồn tại.
            var employees = await _permissionGroupReadService.GetEmployeesByPermissionGroupAsync(
                request.PermissionGroupId,
                cancellationToken);

            if (employees == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền", "PERMISSION_GROUP_NOT_FOUND");

            return employees;
        }
    }
}
