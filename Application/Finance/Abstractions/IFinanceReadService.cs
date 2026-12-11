using Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Finance.Abstractions
{
    /// <summary>
    /// Read-side sổ thu/chi. Payment/Refund là nguồn gốc của thu đơn/hoàn —
    /// dashboard + transactions tổng hợp trực tiếp từ 4 nguồn, không có bảng sao lưu → không double-count.
    /// </summary>
    public interface IFinanceReadService
    {
        Task<CashbookDashboardDto> GetDashboardAsync(DateTime? dateFrom, DateTime? dateTo, CancellationToken cancellationToken);

        Task<PagedResult<CashbookTransactionDto>> GetTransactionsAsync(
            int limit, int offset,
            string? direction, string? sourceType, Guid? categoryId,
            DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken);

        Task<PagedResult<FinanceCategoryDto>> GetCategoriesAsync(string? kind, CancellationToken cancellationToken);

        Task<PagedResult<ExpenseDto>> GetExpensesAsync(
            int limit, int offset, Guid? categoryId, DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken);

        Task<PagedResult<OtherIncomeDto>> GetOtherIncomesAsync(
            int limit, int offset, Guid? categoryId, DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken);

        /// <summary>Danh sách khách còn công nợ (Outstanding &gt; 0), sắp giảm dần.</summary>
        Task<(List<CustomerDebtDto> Debtors, int Total)> GetDebtorsAsync(int limit, int offset, string? search, CancellationToken cancellationToken);

        Task<CustomerDebtDto?> GetCustomerDebtAsync(Guid partnerId, CancellationToken cancellationToken);
    }
}
