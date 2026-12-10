using LHK.Share.Exceptions;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using MediatR;

namespace Application.PermissionGroups.Commands
{
    public class CreatePermissionGroupCommand : IRequest<Guid>
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Guid? CompanyId { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
        public bool Active { get; set; } = true;
    }

    public class CreatePermissionGroupCommandHandler : IRequestHandler<CreatePermissionGroupCommand, Guid>
    {
        private readonly IPermissionGroupService _permissionGroupService;
        private readonly IWorkContext _workContext;
        private readonly ITenantScope _tenantScope;

        public CreatePermissionGroupCommandHandler(IPermissionGroupService permissionGroupService, IWorkContext workContext, ITenantScope tenantScope)
        {
            _permissionGroupService = permissionGroupService;
            _workContext = workContext;
            _tenantScope = tenantScope;
        }

        public async Task<Guid> Handle(CreatePermissionGroupCommand request, CancellationToken cancellationToken)
        {
            // Xác định CompanyId: SuperAdmin có thể chỉ định, UserRoot dùng company của mình
            var companyId = request.CompanyId;
            if (!_workContext.IsSuperAdmin)
            {
                companyId = _workContext.CompanyId;
                if (!companyId.HasValue)
                    throw new UnauthorizedAccessException("Bạn không thuộc về một cửa hàng");
            }

            if (!companyId.HasValue)
                throw new UnauthorizedAccessException("Không xác định được cửa hàng cho nhóm quyền.");

            // Authorize đã xong ở đây; mở tenant scope tường minh cho target company
            // (SuperAdmin không có claim company → cần scope để query + ghi company-owned).
            using (_tenantScope.Begin(companyId.Value))
            {
                // Kiểm tra tên nhóm quyền đã tồn tại chưa trong cùng cửa hàng
                var isExists = await _permissionGroupService.IsNameExistsAsync(request.Name, companyId);
                if (isExists)
                    throw new UserFriendlyException("Tên nhóm quyền đã tồn tại trong cửa hàng này");

                // Tạo nhóm quyền mới
                var permissionGroup = new PermissionGroup
                {
                    Name = request.Name,
                    Description = request.Description,
                    CompanyId = companyId,
                    Permissions = new PermissionList { Items = request.Permissions ?? new List<string>() },
                    Active = request.Active
                };

                await _permissionGroupService.CreateAsync(permissionGroup);

                return permissionGroup.Id;
            }
        }
    }
}

