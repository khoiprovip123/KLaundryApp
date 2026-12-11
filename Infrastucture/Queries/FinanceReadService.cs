using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Finance.Abstractions;
using Domain.Constants;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    /// <summary>
    /// Sổ thu/chi: tổng hợp trực tiếp từ Payment (thu đơn), Refund (hoàn), Expense (chi),
    /// OtherIncome (thu khác) — không có bảng ghi kép nên không double-count.
    /// </summary>
    public class FinanceReadService : IFinanceReadService
    {
        private readonly LaundryDbContext _dbContext;

        public FinanceReadService(LaundryDbContext dbContext) => _dbContext = dbContext;

        public async Task<CashbookDashboardDto> GetDashboardAsync(DateTime? dateFrom, DateTime? dateTo, CancellationToken cancellationToken)
        {
            var (from, to) = NormalizeRange(dateFrom, dateTo);

            var active = FinanceEntryStatus.Active;

            var payments = _dbContext.Payments.AsNoTracking()
                .Where(p => p.Status == active && p.PaymentDate >= from && p.PaymentDate < to);
            var refunds = _dbContext.Refunds.AsNoTracking()
                .Where(r => r.Status == active && r.RefundDate >= from && r.RefundDate < to);
            var expenses = _dbContext.Expenses.AsNoTracking()
                .Where(e => e.Status == active && e.ExpenseDate >= from && e.ExpenseDate < to);
            var incomes = _dbContext.OtherIncomes.AsNoTracking()
                .Where(i => i.Status == active && i.IncomeDate >= from && i.IncomeDate < to);

            var paymentAgg = await payments
                .GroupBy(_ => 1)
                .Select(g => new { Total = g.Sum(p => p.Amount), Count = g.Count() })
                .FirstOrDefaultAsync(cancellationToken) ?? new { Total = 0m, Count = 0 };
            var refundAgg = await refunds
                .GroupBy(_ => 1)
                .Select(g => new { Total = g.Sum(r => r.Amount), Count = g.Count() })
                .FirstOrDefaultAsync(cancellationToken) ?? new { Total = 0m, Count = 0 };
            var expenseAgg = await expenses
                .GroupBy(_ => 1)
                .Select(g => new { Total = g.Sum(e => e.Amount), Count = g.Count() })
                .FirstOrDefaultAsync(cancellationToken) ?? new { Total = 0m, Count = 0 };
            var incomeAgg = await incomes
                .GroupBy(_ => 1)
                .Select(g => new { Total = g.Sum(i => i.Amount), Count = g.Count() })
                .FirstOrDefaultAsync(cancellationToken) ?? new { Total = 0m, Count = 0 };

            var dto = new CashbookDashboardDto
            {
                PaymentIncome = paymentAgg.Total,
                PaymentCount = paymentAgg.Count,
                RefundTotal = refundAgg.Total,
                RefundCount = refundAgg.Count,
                ExpenseTotal = expenseAgg.Total,
                ExpenseCount = expenseAgg.Count,
                OtherIncome = incomeAgg.Total,
                OtherIncomeCount = incomeAgg.Count
            };
            dto.NetFlow = (dto.PaymentIncome + dto.OtherIncome) - (dto.ExpenseTotal + dto.RefundTotal);

            dto.ExpenseByCategory = await expenses
                .GroupBy(e => new { e.CategoryId, e.Category.Name })
                .Select(g => new CashbookCategoryTotal
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.Name,
                    Total = g.Sum(e => e.Amount),
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Total)
                .ToListAsync(cancellationToken);

            var incomeByMethod = await payments
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new CashbookMethodTotal { PaymentMethod = g.Key, Total = g.Sum(p => p.Amount), Count = g.Count() })
                .ToListAsync(cancellationToken);
            var otherByMethod = await incomes
                .GroupBy(i => i.PaymentMethod)
                .Select(g => new CashbookMethodTotal { PaymentMethod = g.Key, Total = g.Sum(i => i.Amount), Count = g.Count() })
                .ToListAsync(cancellationToken);
            dto.IncomeByMethod = incomeByMethod
                .Concat(otherByMethod)
                .GroupBy(m => m.PaymentMethod)
                .Select(g => new CashbookMethodTotal
                {
                    PaymentMethod = g.Key,
                    Total = g.Sum(x => x.Total),
                    Count = g.Sum(x => x.Count)
                })
                .OrderByDescending(m => m.Total)
                .ToList();

            return dto;
        }

        public async Task<PagedResult<CashbookTransactionDto>> GetTransactionsAsync(
            int limit, int offset,
            string? direction, string? sourceType, Guid? categoryId,
            DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken)
        {
            var (from, to) = NormalizeRange(dateFrom, dateTo);
            var active = FinanceEntryStatus.Active;
            var keyword = search?.Trim();

            // ponytail: union 4 nguồn trong bộ nhớ sau khi lấy tối đa limit+offset mỗi nguồn —
            // đủ chính xác cho sổ thu/chi nhỏ; nếu data lớn, chuyển sang SQL UNION view.
            var take = (limit > 0 ? limit : 20) + (offset > 0 ? offset : 0);

            var paymentRows = await _dbContext.Payments.AsNoTracking()
                .Where(p => p.Status == active && p.PaymentDate >= from && p.PaymentDate < to)
                .OrderByDescending(p => p.PaymentDate)
                .Take(take)
                .Select(p => new CashbookTransactionDto
                {
                    Id = p.Id,
                    SourceType = "payment", Direction = "in", Code = p.PaymentCode,
                    CategoryName = "Thu đơn hàng", Content = p.Note ?? "Thanh toán đơn",
                    PaymentMethod = p.PaymentMethod, Amount = p.Amount,
                    OccurredAt = p.PaymentDate ?? p.DateCreated, Status = p.Status,
                    DateCreated = p.DateCreated,
                    CreatedByName = p.CreatedBy != null ? p.CreatedBy.UserName : null,
                    OrderId = p.PaymentOrders.Select(po => po.OrderId).FirstOrDefault(),
                    OrderCode = p.PaymentOrders.Select(po => po.Order.Code).FirstOrDefault(),
                    PartnerId = p.PartnerId, PartnerName = p.Partner != null ? p.Partner.Name : null
                })
                .ToListAsync(cancellationToken);

            var refundRows = await _dbContext.Refunds.AsNoTracking()
                .Where(r => r.Status == active && r.RefundDate >= from && r.RefundDate < to)
                .OrderByDescending(r => r.RefundDate)
                .Take(take)
                .Select(r => new CashbookTransactionDto
                {
                    Id = r.Id,
                    SourceType = "refund", Direction = "out", Code = r.RefundCode,
                    CategoryName = "Hoàn tiền", Content = r.Reason ?? "Hoàn tiền",
                    PaymentMethod = r.PaymentMethod, Amount = r.Amount,
                    OccurredAt = r.RefundDate ?? r.DateCreated, Status = r.Status,
                    DateCreated = r.DateCreated,
                    CreatedByName = r.CreatedBy != null ? r.CreatedBy.UserName : null,
                    OrderId = r.OrderId, PartnerId = r.PartnerId,
                    PartnerName = r.Partner != null ? r.Partner.Name : null
                })
                .ToListAsync(cancellationToken);

            // Expense/OtherIncome giữ cả dòng đã hủy trong sổ (mờ + lý do) để đối soát;
            // Dashboard phía dưới vẫn chỉ tính Active → tổng quỹ luôn nhất quán.
            var expenseRows = await _dbContext.Expenses.AsNoTracking()
                .Where(e => e.ExpenseDate >= from && e.ExpenseDate < to)
                .OrderByDescending(e => e.ExpenseDate)
                .ThenByDescending(e => e.DateCreated)
                .Take(take)
                .Select(e => new CashbookTransactionDto
                {
                    Id = e.Id,
                    SourceType = "expense", Direction = "out", Code = e.ExpenseCode,
                    CategoryName = e.Category.Name, Content = e.Note ?? e.Payee ?? "Khoản chi",
                    PaymentMethod = e.PaymentMethod, Amount = e.Amount,
                    OccurredAt = e.ExpenseDate, Status = e.Status, CancelReason = e.CancelReason,
                    DateCreated = e.DateCreated,
                    CreatedByName = e.CreatedBy != null ? e.CreatedBy.UserName : null
                })
                .ToListAsync(cancellationToken);

            var incomeRows = await _dbContext.OtherIncomes.AsNoTracking()
                .Where(i => i.IncomeDate >= from && i.IncomeDate < to)
                .OrderByDescending(i => i.IncomeDate)
                .ThenByDescending(i => i.DateCreated)
                .Take(take)
                .Select(i => new CashbookTransactionDto
                {
                    Id = i.Id,
                    SourceType = "other_income", Direction = "in", Code = i.IncomeCode,
                    CategoryName = i.Category.Name, Content = i.Note ?? i.Source ?? "Thu khác",
                    PaymentMethod = i.PaymentMethod, Amount = i.Amount,
                    OccurredAt = i.IncomeDate, Status = i.Status, CancelReason = i.CancelReason,
                    DateCreated = i.DateCreated,
                    CreatedByName = i.CreatedBy != null ? i.CreatedBy.UserName : null
                })
                .ToListAsync(cancellationToken);

            var all = paymentRows.Concat(refundRows).Concat(expenseRows).Concat(incomeRows);

            if (!string.IsNullOrWhiteSpace(direction) && direction != "all")
                all = all.Where(t => t.Direction == direction);
            if (!string.IsNullOrWhiteSpace(sourceType) && sourceType != "all")
                all = all.Where(t => t.SourceType == sourceType);
            if (categoryId.HasValue)
                all = all.Where(t => t.SourceType == "expense" || t.SourceType == "other_income"); // category lọc ở FE theo tên
            if (!string.IsNullOrWhiteSpace(keyword))
                all = all.Where(t =>
                    t.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    t.Content.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (t.PartnerName != null && t.PartnerName.Contains(keyword, StringComparison.OrdinalIgnoreCase)));

            var totalItems = all.Count();
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;
            var items = all
                .OrderByDescending(t => t.OccurredAt)
                .ThenByDescending(t => t.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .ToList();

            return new PagedResult<CashbookTransactionDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<PagedResult<FinanceCategoryDto>> GetCategoriesAsync(string? kind, CancellationToken cancellationToken)
        {
            var query = _dbContext.FinanceCategories.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(kind) && kind != "all")
                query = query.Where(c => c.Kind == kind);

            var items = await query
                .OrderBy(c => c.Kind).ThenBy(c => c.Name)
                .Select(c => new FinanceCategoryDto
                {
                    Id = c.Id, Kind = c.Kind, Name = c.Name, Active = c.Active, DateCreated = c.DateCreated
                })
                .ToListAsync(cancellationToken);

            // Số giao dịch active tháng hiện tại theo danh mục — cho FE hiển thị "x giao dịch tháng này".
            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);
            var expenseCounts = await _dbContext.Expenses.AsNoTracking()
                .Where(e => e.Status == FinanceEntryStatus.Active && e.ExpenseDate >= monthStart && e.ExpenseDate < monthEnd)
                .GroupBy(e => e.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);
            var incomeCounts = await _dbContext.OtherIncomes.AsNoTracking()
                .Where(i => i.Status == FinanceEntryStatus.Active && i.IncomeDate >= monthStart && i.IncomeDate < monthEnd)
                .GroupBy(i => i.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

            foreach (var dto in items)
                dto.UsageCount = dto.Kind == "expense"
                    ? expenseCounts.GetValueOrDefault(dto.Id)
                    : incomeCounts.GetValueOrDefault(dto.Id);

            return new PagedResult<FinanceCategoryDto>(items.Count, 0, items.Count) { Items = items };
        }

        public async Task<PagedResult<ExpenseDto>> GetExpensesAsync(
            int limit, int offset, Guid? categoryId, DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken)
        {
            var (from, to) = NormalizeRange(dateFrom, dateTo);
            var query = _dbContext.Expenses.AsNoTracking()
                .Where(e => e.ExpenseDate >= from && e.ExpenseDate < to);
            if (categoryId.HasValue) query = query.Where(e => e.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(e =>
                    e.ExpenseCode.Contains(keyword) ||
                    (e.Note != null && e.Note.Contains(keyword)) ||
                    (e.Payee != null && e.Payee.Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;
            var items = await query
                .OrderByDescending(e => e.ExpenseDate)
                .ThenByDescending(e => e.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .Select(e => new ExpenseDto
                {
                    Id = e.Id, ExpenseCode = e.ExpenseCode, Amount = e.Amount,
                    CategoryId = e.CategoryId, CategoryName = e.Category.Name,
                    ExpenseDate = e.ExpenseDate, PaymentMethod = e.PaymentMethod,
                    Payee = e.Payee, Note = e.Note, Status = e.Status,
                    CancelReason = e.CancelReason,
                    CreatedByName = e.CreatedBy != null ? e.CreatedBy.UserName : null,
                    DateCreated = e.DateCreated
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<ExpenseDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<PagedResult<OtherIncomeDto>> GetOtherIncomesAsync(
            int limit, int offset, Guid? categoryId, DateTime? dateFrom, DateTime? dateTo, string? search,
            CancellationToken cancellationToken)
        {
            var (from, to) = NormalizeRange(dateFrom, dateTo);
            var query = _dbContext.OtherIncomes.AsNoTracking()
                .Where(i => i.IncomeDate >= from && i.IncomeDate < to);
            if (categoryId.HasValue) query = query.Where(i => i.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(i =>
                    i.IncomeCode.Contains(keyword) ||
                    (i.Note != null && i.Note.Contains(keyword)) ||
                    (i.Source != null && i.Source.Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;
            var items = await query
                .OrderByDescending(i => i.IncomeDate)
                .ThenByDescending(i => i.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .Select(i => new OtherIncomeDto
                {
                    Id = i.Id, IncomeCode = i.IncomeCode, Amount = i.Amount,
                    CategoryId = i.CategoryId, CategoryName = i.Category.Name,
                    IncomeDate = i.IncomeDate, PaymentMethod = i.PaymentMethod,
                    Source = i.Source, Note = i.Note, Status = i.Status,
                    CancelReason = i.CancelReason,
                    CreatedByName = i.CreatedBy != null ? i.CreatedBy.UserName : null,
                    DateCreated = i.DateCreated
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<OtherIncomeDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<(List<CustomerDebtDto>, int)> GetDebtorsAsync(int limit, int offset, string? search, CancellationToken cancellationToken)
        {
            // Công nợ sống trên Order (Residual đã gồm giảm giá + hoàn tiền) — GROUP BY ở SQL,
            // chỉ kéo về danh sách khách còn nợ (bounded theo số khách, không theo số đơn).
            var query = _dbContext.Orders.AsNoTracking()
                .Where(o => o.Residual > 0 && o.PartnerId != null);

            // Server search theo tên/mã/SĐT khách — lọc trước GROUP BY để tổng trang cũng đúng.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim().ToLower();
                query = query.Where(o =>
                    (o.Partner!.Name != null && o.Partner.Name.ToLower().Contains(keyword)) ||
                    (o.Partner!.Ref != null && o.Partner.Ref.ToLower().Contains(keyword)) ||
                    (o.Partner!.Phone != null && o.Partner.Phone.ToLower().Contains(keyword)));
            }

            var grouped = await query
                .GroupBy(o => o.PartnerId!.Value)
                .Select(g => new CustomerDebtDto
                {
                    PartnerId = g.Key,
                    PartnerName = g.Max(x => x.Partner!.Name) ?? string.Empty,
                    PartnerRef = g.Max(x => x.Partner!.Ref) ?? string.Empty,
                    Phone = g.Max(x => x.Partner!.Phone),
                    TotalOrderValue = g.Sum(x => x.TotalPrice - x.DiscountAmount),
                    TotalPaid = g.Sum(x => x.PaidAmount),
                    TotalRefunded = g.Sum(x => x.RefundedAmount),
                    Outstanding = g.Sum(x => x.Residual)
                })
                .OrderByDescending(d => d.Outstanding)
                .ToListAsync(cancellationToken);

            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 50;
            return (grouped.Skip(safeOffset).Take(safeLimit).ToList(), grouped.Count);
        }

        public async Task<CustomerDebtDto?> GetCustomerDebtAsync(Guid partnerId, CancellationToken cancellationToken)
        {
            var partner = await _dbContext.Partners.AsNoTracking()
                .Where(p => p.Id == partnerId)
                .Select(p => new { p.Name, p.Ref, p.Phone })
                .FirstOrDefaultAsync(cancellationToken);
            if (partner == null) return null;

            // Tổng hợp SUM ở SQL; chỉ kéo danh sách đơn còn nợ (Residual > 0) về RAM.
            var totals = await _dbContext.Orders.AsNoTracking()
                .Where(o => o.PartnerId == partnerId)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    TotalOrderValue = g.Sum(o => o.TotalPrice - o.DiscountAmount),
                    TotalPaid = g.Sum(o => o.PaidAmount),
                    TotalRefunded = g.Sum(o => o.RefundedAmount),
                    Outstanding = g.Sum(o => o.Residual)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var outstandingOrders = await _dbContext.Orders.AsNoTracking()
                .Where(o => o.PartnerId == partnerId && o.Residual > 0)
                .OrderByDescending(o => o.DateCreated)
                .Select(o => new OutstandingOrderDto
                {
                    OrderId = o.Id, OrderCode = o.Code, DateCreated = o.DateCreated,
                    NetTotal = o.NetTotal, PaidAmount = o.PaidAmount,
                    Residual = o.Residual, Status = o.Status
                })
                .ToListAsync(cancellationToken);

            return new CustomerDebtDto
            {
                PartnerId = partnerId,
                PartnerName = partner.Name ?? string.Empty,
                PartnerRef = partner.Ref ?? string.Empty,
                Phone = partner.Phone,
                TotalOrderValue = totals?.TotalOrderValue ?? 0m,
                TotalPaid = totals?.TotalPaid ?? 0m,
                TotalRefunded = totals?.TotalRefunded ?? 0m,
                Outstanding = totals?.Outstanding ?? 0m,
                OutstandingOrders = outstandingOrders
            };
        }

        private static (DateTime From, DateTime To) NormalizeRange(DateTime? dateFrom, DateTime? dateTo)
        {
            var from = dateFrom?.Date ?? DateTime.MinValue;
            var to = dateTo.HasValue ? dateTo.Value.Date.AddDays(1) : DateTime.MaxValue;
            return (from, to);
        }
    }
}
