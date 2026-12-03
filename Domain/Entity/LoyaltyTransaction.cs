using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Ledger loyalty: mọi cộng/trừ/điều chỉnh/đảo điểm-lượt là một dòng giao dịch có thể truy vết.
    /// IdempotencyKey duy nhất chống cấp trùng khi retry (vd "order:{id}:delivered").
    /// </summary>
    public class LoyaltyTransaction : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid PartnerId { get; set; }
        public Partner Partner { get; set; }

        /// <summary>Constants.LoyaltyTransactionType.</summary>
        public string Type { get; set; } = string.Empty;
        public int PointsDelta { get; set; }
        public int WashDelta { get; set; }

        /// <summary>Số tiền đủ điều kiện phát sinh giao dịch (tùy chọn, để đối chiếu).</summary>
        public decimal? AmountEligible { get; set; }

        /// <summary>Nguồn phát sinh, vd "order".</summary>
        public string? SourceType { get; set; }
        public Guid? SourceId { get; set; }

        /// <summary>Khóa chống trùng — unique index. Null với điều chỉnh thủ công.</summary>
        public string? IdempotencyKey { get; set; }

        /// <summary>Giao dịch gốc nếu đây là giao dịch đảo.</summary>
        public Guid? ReversalOfTransactionId { get; set; }

        public string? Reason { get; set; }
    }
}
