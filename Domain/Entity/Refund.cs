using Domain.Constants;
using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Giao dịch hoàn tiền thực tế (trả lại tiền cho khách). Không xóa vật lý;
    /// hủy bằng MarkCancelled để giữ lịch sử. Hoàn không được vượt số đã thu còn có thể hoàn.
    /// </summary>
    public class Refund : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid? PartnerId { get; set; }
        public Partner Partner { get; set; }
        public Guid OrderId { get; set; }
        public Order Order { get; set; }

        /// <summary>Payment gốc liên quan (tùy chọn — hoàn theo đơn là đủ trong MVP).</summary>
        public Guid? PaymentId { get; set; }

        public string RefundCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime? RefundDate { get; set; }
        public string? Reason { get; set; }
        public string Status { get; set; } = FinanceEntryStatus.Active;

        public void MarkCancelled(string reason, DateTime now)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Hoàn tiền này đã bị hủy trước đó.");

            Status = FinanceEntryStatus.Cancelled;
            Reason = string.IsNullOrWhiteSpace(Reason) ? reason : $"{Reason}\n[Hủy: {now:yyyy-MM-dd HH:mm:ss}] {reason}";
        }
    }
}
