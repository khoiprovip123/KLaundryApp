using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Domain.Services.Queries;

namespace Application.Services.Abstractions
{
    /// <summary>
    /// Read-side của Service. Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// Company luôn được truyền tường minh (không dùng IWorkContext trong service).
    /// </summary>
    public interface IServiceReadService
    {
        Task<PagedResult<ServiceDto>> GetServicesAsync(
            Guid companyId,
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company.</summary>
        Task<ServiceDto?> GetServiceByIdAsync(
            Guid companyId,
            Guid serviceId,
            CancellationToken cancellationToken);
    }
}
