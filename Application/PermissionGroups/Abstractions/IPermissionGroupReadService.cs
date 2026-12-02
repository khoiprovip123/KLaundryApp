using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.PermissionGroups.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu nhóm quyền (query + projection DTO) từ tầng hạ tầng.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IPermissionGroupReadService
    {
        Task<PagedResult<PermissionGroupDto>> GetPermissionGroupsAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken);

        Task<PermissionGroupDto?> GetPermissionGroupByIdAsync(
            Guid permissionGroupId,
            bool includeEmployees,
            CancellationToken cancellationToken);

        /// <summary>
        /// Trả null khi nhóm quyền không tồn tại hoặc thuộc company khác.
        /// </summary>
        Task<List<EmployeeDto>?> GetEmployeesByPermissionGroupAsync(
            Guid permissionGroupId,
            CancellationToken cancellationToken);
    }
}
