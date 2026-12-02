using LHK.Share.Exceptions;
using Domain.Service;
using MediatR;

namespace Application.PermissionGroups.Commands
{
    public class RemoveEmployeesFromPermissionGroupCommand : IRequest<Unit>
    {
        public Guid PermissionGroupId { get; set; }
        public List<string> EmployeeIds { get; set; } = new List<string>();
    }

    public class RemoveEmployeesFromPermissionGroupCommandHandler : IRequestHandler<RemoveEmployeesFromPermissionGroupCommand, Unit>
    {
        private readonly IPermissionGroupService _permissionGroupService;

        public RemoveEmployeesFromPermissionGroupCommandHandler(IPermissionGroupService permissionGroupService)
        {
            _permissionGroupService = permissionGroupService;
        }

        public async Task<Unit> Handle(RemoveEmployeesFromPermissionGroupCommand request, CancellationToken cancellationToken)
        {
            // GetByIdAsync đi qua repository có global query filter → chỉ thấy nhóm của company hiện tại.
            var permissionGroup = await _permissionGroupService.GetByIdAsync(request.PermissionGroupId);

            if (permissionGroup == null)
                throw new UserFriendlyException("Không tìm thấy nhóm quyền");

            // Xóa các nhân viên khỏi nhóm quyền
            await _permissionGroupService.RemoveEmployeesFromPermissionGroupAsync(request.PermissionGroupId, request.EmployeeIds);

            return Unit.Value;
        }
    }
}

