using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Companies.Queries;
using Application.DTOs;
using Domain.Entity;

namespace Application.Companies.Abstractions
{
    /// <summary>
    /// Read-side của Company. Company là dữ liệu global (admin/SuperAdmin),
    /// không company-scoped nên không có filter theo tenant.
    /// Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// </summary>
    public interface ICompanyReadService
    {
        Task<PagedResult<CompanyDto>> GetCompaniesAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại.</summary>
        Task<Company?> GetCompanyByIdAsync(
            Guid id,
            CancellationToken cancellationToken);
    }
}
