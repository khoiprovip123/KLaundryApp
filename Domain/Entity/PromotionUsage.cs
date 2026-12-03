using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Lịch sử promotion được áp lên đơn (tự động hoặc nhân viên chọn).
    /// Unique (PromotionId, OrderId) chống áp trùng khi retry.
    /// </summary>
    public class PromotionUsage : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid PromotionId { get; set; }
        public Promotion Promotion { get; set; }
        public Guid OrderId { get; set; }
        public Order Order { get; set; }
        public Guid? PartnerId { get; set; }
        public decimal DiscountAmount { get; set; }
        public DateTime UsedAt { get; set; }

        /// <summary>Thời điểm đảo (khi đơn bị hủy/xóa sau khi đã áp).</summary>
        public DateTime? ReversedAt { get; set; }
    }
}
