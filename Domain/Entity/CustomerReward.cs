using Domain.Constants;
using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Quyền lợi/voucher đã cấp cho khách (từ promotion milestone, đổi điểm, hoặc cấp thủ công).
    /// SourceKey duy nhất chống cấp trùng (vd "promo:{promoId}:customer:{partnerId}:milestone:{n}").
    /// </summary>
    public class CustomerReward : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid PartnerId { get; set; }
        public Partner Partner { get; set; }
        public Guid? PromotionId { get; set; }
        public Promotion Promotion { get; set; }

        /// <summary>Constants.PromotionRewardType.</summary>
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        public Guid? FreeServiceId { get; set; }
        public Service? FreeService { get; set; }
        public decimal? FreeMaxWeight { get; set; }
        public string? FreeServiceName { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Status { get; set; } = RewardStatus.Available;
        public DateTime IssuedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }

        /// <summary>Khóa chống cấp trùng — unique index. Null với cấp thủ công.</summary>
        public string? SourceKey { get; set; }
        public string? Note { get; set; }

        public void Issue(string code)
        {
            Code = code;
            Status = RewardStatus.Available;
            IssuedAt = DateTime.UtcNow;
            if (ExpiresAt.HasValue && ExpiresAt.Value <= IssuedAt)
                throw new ArgumentException("Hạn sử dụng phần thưởng phải sau thời điểm cấp.");
        }

        public bool IsRedeemable(DateTime now)
            => Status == RewardStatus.Available && (!ExpiresAt.HasValue || ExpiresAt.Value > now);

        public void MarkExpired(DateTime now)
        {
            if (Status == RewardStatus.Used)
                throw new InvalidOperationException("Phần thưởng đã sử dụng, không thể hết hạn.");
            if (IsRedeemable(now))
                throw new InvalidOperationException("Phần thưởng còn hạn sử dụng.");
            Status = RewardStatus.Expired;
        }

        public void Use(DateTime now)
        {
            if (!IsRedeemable(now))
                throw new InvalidOperationException("Phần thưởng không còn khả dụng (đã dùng hoặc hết hạn).");
            Status = RewardStatus.Used;
        }

        /// <summary>Thu hồi (khi đơn phát sinh lượt bị đảo/hủy và reward chưa dùng).</summary>
        public void Revoke(string reason)
        {
            if (Status == RewardStatus.Used)
                throw new InvalidOperationException("Phần thưởng đã sử dụng — xử lý theo chính sách điều chỉnh, không thu hồi trực tiếp.");
            if (Status == RewardStatus.Revoked)
                return;
            Status = RewardStatus.Revoked;
            Note = string.IsNullOrWhiteSpace(Note) ? reason : $"{Note}\n[Thu hồi] {reason}";
        }
    }
}
