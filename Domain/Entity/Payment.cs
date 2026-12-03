using Domain.Constants;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entity
{
    public class Payment : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid? PartnerId { get; set; }
        public Partner Partner { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime? PaymentDate { get; set; }
        public string? Note { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        /// <summary>Constants.FinanceEntryStatus: active | cancelled (hủy = đảo, không xóa lịch sử).</summary>
        public string Status { get; set; } = FinanceEntryStatus.Active;
        public DateTime? CancelledAt { get; set; }
        public ICollection<PaymentOrder> PaymentOrders { get; set; } = new List<PaymentOrder>();

        public void MarkCancelled(string? reason, DateTime now)
        {
            if (Status == FinanceEntryStatus.Cancelled)
                throw new InvalidOperationException("Thanh toán này đã bị hủy trước đó.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Hủy thanh toán phải có lý do.");

            Status = FinanceEntryStatus.Cancelled;
            CancelledAt = now;
            var currentNote = string.IsNullOrWhiteSpace(Note) ? "" : Note + "\n";
            Note = $"{currentNote}[Hủy: {now:yyyy-MM-dd HH:mm:ss}] {reason}";
        }
    }
}
