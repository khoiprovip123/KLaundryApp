using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.Employees.Abstractions
{
    /// <summary>
    /// Đọc dữ liệu nhân viên (query + projection DTO) từ tầng hạ tầng.
    /// Mọi truy vấn luôn lọc theo companyId để đảm bảo cách ly tenant.
    /// </summary>
    public interface IEmployeeReadService
    {
        Task<PagedResult<EmployeeDto>> GetEmployeesAsync(
            Guid companyId,
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken);

        Task<EmployeeDto?> GetEmployeeByIdAsync(
            Guid companyId,
            string employeeId,
            CancellationToken cancellationToken);
    }
}
