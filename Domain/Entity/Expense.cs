using Domain.Constants;
using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Khoản chi vận hành của cửa hàng. Không xóa vật lý — hủy bằng MarkCancelled.
    /// Sửa/số dư tổng hợp phải loại các bản ghi cancelled.
    /// </summary>
    public class Expense : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public string ExpenseCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public FinanceCategory Category { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;

        /// <summary>Người nhận / nhà cung cấp (tùy chọn).</summary>
        public string? Payee { get; set; }
        public string? Note { get; set; }

        public string Status { get; set; } = FinanceEntryStatus.Active;
        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }

        public void UpdateDetails(decimal amount, Guid categoryId, DateTime expenseDate, string paymentMethod, string? payee, string? note)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Khoản chi đã hủy, không thể sửa.");
            if (amount <= 0)
                throw new ArgumentException("Số tiền phải lớn hơn 0.");
            Amount = amount;
            CategoryId = categoryId;
            ExpenseDate = expenseDate;
            PaymentMethod = paymentMethod;
            Payee = payee;
            Note = note;
        }

        public void MarkCancelled(string reason, DateTime now)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Khoản chi này đã bị hủy trước đó.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Hủy khoản chi phải có lý do.");

            Status = FinanceEntryStatus.Cancelled;
            CancelReason = reason;
            CancelledAt = now;
        }
    }
}
