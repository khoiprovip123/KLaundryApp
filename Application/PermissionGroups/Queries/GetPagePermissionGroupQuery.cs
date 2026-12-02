using Application.DTOs;
using Application.PermissionGroups.Abstractions;
using MediatR;

namespace Application.PermissionGroups.Queries
{
    public class GetPagePermissionGroupQuery : IRequest<PagedResult<PermissionGroupDto>>
    {
        public int Limit { get; set; } = 10;
        public int Offset { get; set; } = 0;

        // Giữ cho API contract; handler bỏ qua, company scoping do global query filter.
        public Guid? CompanyId { get; set; }
    }

    public class GetPagePermissionGroupQueryHandler : IRequestHandler<GetPagePermissionGroupQuery, PagedResult<PermissionGroupDto>>
    {
        private readonly IPermissionGroupReadService _permissionGroupReadService;

        public GetPagePermissionGroupQueryHandler(
            IPermissionGroupReadService permissionGroupReadService)
        {
            _permissionGroupReadService = permissionGroupReadService;
        }

        public async Task<PagedResult<PermissionGroupDto>> Handle(GetPagePermissionGroupQuery request, CancellationToken cancellationToken)
        {
            return await _permissionGroupReadService.GetPermissionGroupsAsync(
                request.Limit,
                request.Offset,
                cancellationToken);
        }
    }
}
