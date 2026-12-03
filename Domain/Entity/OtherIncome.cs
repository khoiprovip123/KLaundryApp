using Domain.Constants;
using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Khoản thu khác (không phải thanh toán đơn hàng — nguồn thu đơn là Payment, tránh double-count).
    /// Không xóa vật lý — hủy bằng MarkCancelled.
    /// </summary>
    public class OtherIncome : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public string IncomeCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public FinanceCategory Category { get; set; }
        public DateTime IncomeDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;

        /// <summary>Người nộp / nguồn thu (tùy chọn).</summary>
        public string? Source { get; set; }
        public string? Note { get; set; }

        public string Status { get; set; } = FinanceEntryStatus.Active;
        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }

        public void UpdateDetails(decimal amount, Guid categoryId, DateTime incomeDate, string paymentMethod, string? source, string? note)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Khoản thu đã hủy, không thể sửa.");
            if (amount <= 0)
                throw new ArgumentException("Số tiền phải lớn hơn 0.");
            Amount = amount;
            CategoryId = categoryId;
            IncomeDate = incomeDate;
            PaymentMethod = paymentMethod;
            Source = source;
            Note = note;
        }

        public void MarkCancelled(string reason, DateTime now)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Khoản thu này đã bị hủy trước đó.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Hủy khoản thu phải có lý do.");

            Status = FinanceEntryStatus.Cancelled;
            CancelReason = reason;
            CancelledAt = now;
        }
    }
}
