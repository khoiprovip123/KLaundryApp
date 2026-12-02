using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Partners.Queries;

namespace Application.Partners.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu khách hàng (query + projection DTO) từ tầng hạ tầng.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IPartnerReadService
    {
        Task<PagedResult<PartnerDto>> GetPartnersAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company hiện tại.</summary>
        Task<PartnerDto?> GetPartnerByIdAsync(
            Guid partnerId,
            CancellationToken cancellationToken);
    }
}
