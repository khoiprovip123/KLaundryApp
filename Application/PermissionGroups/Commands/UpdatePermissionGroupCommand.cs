using LHK.Share.Exceptions;
using Domain.Service;
using MediatR;

namespace Application.PermissionGroups.Commands
{
    public class UpdatePermissionGroupCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
        public bool Active { get; set; }
    }

    public class UpdatePermissionGroupCommandHandler : IRequestHandler<UpdatePermissionGroupCommand, Unit>
    {
        private readonly IPermissionGroupService _permissionGroupService;

        public UpdatePermissionGroupCommandHandler(IPermissionGroupService permissionGroupService)
        {
            _permissionGroupService = permissionGroupService;
        }

        public async Task<Unit> Handle(UpdatePermissionGroupCommand request, CancellationToken cancellationToken)
        {
            // GetByIdAsync đi qua repository có global query filter → chỉ thấy nhóm của company hiện tại.
            var permissionGroup = await _permissionGroupService.GetByIdAsync(request.Id);

            if (permissionGroup == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền");

            // Kiểm tra tên nhóm quyền đã tồn tại chưa (trừ chính nó)
            var isExists = await _permissionGroupService.IsNameExistsAsync(request.Name, permissionGroup.CompanyId, request.Id);
            if (isExists)
                throw new UserFriendlyException("Tên nhóm quyền đã tồn tại trong cửa hàng này");

            // Cập nhật thông tin
            permissionGroup.UpdateDetails(request.Name, request.Description, request.Permissions, request.Active);

            await _permissionGroupService.UpdateAsync(permissionGroup);

            return Unit.Value;
        }
    }
}

