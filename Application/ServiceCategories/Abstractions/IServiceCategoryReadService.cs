using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.ServiceCategories.Queries;

namespace Application.ServiceCategories.Abstractions
{
    /// <summary>
    /// Read-side của Loại dịch vụ. Query + projection EF nằm ở Infrastucture.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IServiceCategoryReadService
    {
        Task<PagedResult<ServiceCategoryDto>> GetCategoriesAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        /// <summary>Loại đang được ít nhất 1 dịch vụ sử dụng?</summary>
        Task<bool> IsInUseAsync(Guid categoryId, CancellationToken cancellationToken);
    }
}
