using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.PermissionGroups.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu nhóm quyền (query + projection DTO) từ tầng hạ tầng.
    /// Mọi truy vấn luôn lọc theo companyId để đảm bảo cách ly tenant.
    /// </summary>
    public interface IPermissionGroupReadService
    {
        Task<PagedResult<PermissionGroupDto>> GetPermissionGroupsAsync(
            Guid companyId,
            int limit,
            int offset,
            CancellationToken cancellationToken);

        Task<PermissionGroupDto?> GetPermissionGroupByIdAsync(
            Guid companyId,
            Guid permissionGroupId,
            bool includeEmployees,
            CancellationToken cancellationToken);

        /// <summary>
        /// Trả null khi nhóm quyền không tồn tại hoặc thuộc company khác.
        /// </summary>
        Task<List<EmployeeDto>?> GetEmployeesByPermissionGroupAsync(
            Guid companyId,
            Guid permissionGroupId,
            CancellationToken cancellationToken);
    }
}
