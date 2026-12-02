using LHK.Share.Exceptions;
using Domain.Service;
using MediatR;

namespace Application.PermissionGroups.Commands
{
    public class DeletePermissionGroupCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeletePermissionGroupCommandHandler : IRequestHandler<DeletePermissionGroupCommand, Unit>
    {
        private readonly IPermissionGroupService _permissionGroupService;

        public DeletePermissionGroupCommandHandler(IPermissionGroupService permissionGroupService)
        {
            _permissionGroupService = permissionGroupService;
        }

        public async Task<Unit> Handle(DeletePermissionGroupCommand request, CancellationToken cancellationToken)
        {
            // GetByIdAsync đi qua repository có global query filter → chỉ thấy nhóm của company hiện tại.
            var permissionGroup = await _permissionGroupService.GetByIdAsync(request.Id);

            if (permissionGroup == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền");

            // Xóa nhóm quyền (service sẽ tự động xóa các liên kết với nhân viên thông qua cascade delete)
            await _permissionGroupService.DeleteAsync(permissionGroup);

            return Unit.Value;
        }
    }
}

