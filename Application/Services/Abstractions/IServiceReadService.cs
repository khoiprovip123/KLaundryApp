using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Services.Queries;

namespace Application.Services.Abstractions
{
    /// <summary>
    /// Read-side của Service. Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IServiceReadService
    {
        Task<PagedResult<ServiceDto>> GetServicesAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company hiện tại.</summary>
        Task<ServiceDto?> GetServiceByIdAsync(
            Guid serviceId,
            CancellationToken cancellationToken);
    }
}
