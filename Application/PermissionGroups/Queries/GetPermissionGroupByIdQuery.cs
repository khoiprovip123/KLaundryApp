using Application.DTOs;
using Application.PermissionGroups.Abstractions;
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

        public GetPermissionGroupByIdQueryHandler(
            IPermissionGroupReadService permissionGroupReadService)
        {
            _permissionGroupReadService = permissionGroupReadService;
        }

        public async Task<PermissionGroupDto> Handle(GetPermissionGroupByIdQuery request, CancellationToken cancellationToken)
        {
            // Global query filter đảm bảo nhóm khác company → null, coi như không tồn tại.
            var permissionGroup = await _permissionGroupReadService.GetPermissionGroupByIdAsync(
                request.Id,
                request.IncludeEmployees,
                cancellationToken);

            if (permissionGroup == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền", "PERMISSION_GROUP_NOT_FOUND");

            return permissionGroup;
        }
    }
}
