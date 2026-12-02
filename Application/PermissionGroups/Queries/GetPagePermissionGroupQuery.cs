using Application.DTOs;
using Application.PermissionGroups.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.PermissionGroups.Queries
{
    public class GetPagePermissionGroupQuery : IRequest<PagedResult<PermissionGroupDto>>
    {
        public int Limit { get; set; } = 10;
        public int Offset { get; set; } = 0;

        // Giữ cho API contract; handler bỏ qua và dùng CompanyId từ work context.
        public Guid? CompanyId { get; set; }
    }

    public class GetPagePermissionGroupQueryHandler : IRequestHandler<GetPagePermissionGroupQuery, PagedResult<PermissionGroupDto>>
    {
        private readonly IPermissionGroupReadService _permissionGroupReadService;
        private readonly IWorkContext _workContext;

        public GetPagePermissionGroupQueryHandler(
            IPermissionGroupReadService permissionGroupReadService,
            IWorkContext workContext)
        {
            _permissionGroupReadService = permissionGroupReadService;
            _workContext = workContext;
        }

        public async Task<PagedResult<PermissionGroupDto>> Handle(GetPagePermissionGroupQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: app token phải mang company; không tin CompanyId do client gửi lên.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _permissionGroupReadService.GetPermissionGroupsAsync(
                companyId.Value,
                request.Limit,
                request.Offset,
                cancellationToken);
        }
    }
}
