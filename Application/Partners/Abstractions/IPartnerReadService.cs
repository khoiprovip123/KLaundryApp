using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Partners.Queries;

namespace Application.Partners.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu khách hàng (query + projection DTO) từ tầng hạ tầng.
    /// Mọi truy vấn luôn lọc theo companyId để đảm bảo cách ly tenant.
    /// </summary>
    public interface IPartnerReadService
    {
        Task<PagedResult<PartnerDto>> GetPartnersAsync(
            Guid companyId,
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company.</summary>
        Task<PartnerDto?> GetPartnerByIdAsync(
            Guid companyId,
            Guid partnerId,
            CancellationToken cancellationToken);
    }
}
