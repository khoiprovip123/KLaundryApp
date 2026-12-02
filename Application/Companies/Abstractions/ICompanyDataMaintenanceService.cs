using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Companies.Abstractions
{
    /// <summary>
    /// Cross-tenant maintenance: xóa toàn bộ dữ liệu nghiệp vụ của một company.
    /// EF query + orchestration xoá nằm ở Infrastucture; handler chỉ kiểm tra quyền rồi điều phối.
    /// </summary>
    public interface ICompanyDataMaintenanceService
    {
        Task DeleteCompanyDataAsync(Guid targetCompanyId, CancellationToken cancellationToken);
    }
}
