using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Lịch sử sử dụng quyền lợi: reward được áp lên đơn nào, giảm bao nhiêu.
    /// Unique index CustomerRewardId chống redeem hai lần (double click/concurrent).
    /// </summary>
    public class RewardRedemption : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid CustomerRewardId { get; set; }
        public CustomerReward CustomerReward { get; set; }
        public Guid OrderId { get; set; }
        public Order Order { get; set; }
        public decimal DiscountAmount { get; set; }
        public DateTime RedeemedAt { get; set; }
        public string? RedeemedById { get; set; }
    }
}
