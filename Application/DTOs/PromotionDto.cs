using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    /// <summary>Quyền lợi/voucher của khách.</summary>
    public class CustomerRewardDto
    {
        public Guid Id { get; set; }
        public Guid PartnerId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        public Guid? FreeServiceId { get; set; }
        public string? FreeServiceName { get; set; }
        public decimal? FreeMaxWeight { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? Note { get; set; }
        public Guid? PromotionId { get; set; }
        public string? PromotionName { get; set; }
    }

    public class PromotionDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string ConditionType { get; set; } = string.Empty;
        public int? ConditionCount { get; set; }
        public decimal? ConditionAmount { get; set; }
        public int? ConditionPeriodDays { get; set; }
        public Guid? ConditionServiceId { get; set; }
        public string? ConditionServiceName { get; set; }
        public string? WeekDays { get; set; }
        public bool IsNewCustomerOnly { get; set; }
        public bool IsBirthdayOnly { get; set; }
        public decimal? MinWeight { get; set; }
        public decimal? MinOrderAmount { get; set; }
        public int? PerCustomerLimit { get; set; }
        public bool AutoApply { get; set; }
        public bool Stackable { get; set; }
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        public Guid? RewardFreeServiceId { get; set; }
        public string? RewardFreeServiceName { get; set; }
        public decimal? RewardFreeMaxWeight { get; set; }
        public int? RewardValidityDays { get; set; }
        public bool RepeatCycle { get; set; }
        public string? DescriptionText { get; set; }
        public DateTime DateCreated { get; set; }
    }

    public class RewardRedemptionDto
    {
        public Guid Id { get; set; }
        public Guid CustomerRewardId { get; set; }
        public string RewardCode { get; set; } = string.Empty;
        public string RewardType { get; set; } = string.Empty;
        public Guid OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public string? PartnerName { get; set; }
        public decimal DiscountAmount { get; set; }
        public DateTime RedeemedAt { get; set; }
        public string? RedeemedByName { get; set; }
    }

    /// <summary>Tiến trình tích lũy của khách trong từng chương trình milestone.</summary>
    public class PromotionProgressDto
    {
        public Guid PromotionId { get; set; }
        public string PromotionName { get; set; } = string.Empty;
        public string ConditionType { get; set; } = string.Empty;
        /// <summary>Giá trị hiện tại (số lượt / số tiền chi tiêu).</summary>
        public decimal CurrentValue { get; set; }
        /// <summary>Ngưỡng cần đạt.</summary>
        public decimal TargetValue { get; set; }
        public string? DescriptionText { get; set; }
    }

    /// <summary>Ưu đãi có thể áp lên một đơn cụ thể (voucher của khách hoặc promotion tức thời).</summary>
    public class ApplicableOfferDto
    {
        /// <summary>"reward" (voucher/phần thưởng) hoặc "promotion".</summary>
        public string Kind { get; set; } = string.Empty;
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        /// <summary>Số tiền ưu đãi tính cho đơn này (server tính, client chỉ hiển thị).</summary>
        public decimal DiscountAmount { get; set; }
        /// <summary>false → reward khách có nhưng không áp được lên đơn này (hiện mờ kèm lý do).</summary>
        public bool Applicable { get; set; } = true;
        /// <summary>Lý do không áp dụng khi Applicable = false.</summary>
        public string? NotApplicableReason { get; set; }
        public DateTime? ExpiresAt { get; set; }
        /// <summary>Nhãn mô tả ngắn, vd "Giảm 10% (tối đa 50.000đ)".</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>Tiến độ tích lũy của một khách đối với một chương trình milestone.</summary>
    public class PromotionCustomerProgressDto
    {
        public Guid PartnerId { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        /// <summary>Số lượt giặt / số lần dùng dịch vụ / tổng chi tiêu hiện có.</summary>
        public decimal CurrentValue { get; set; }
        /// <summary>Ngưỡng cần đạt để nhận thưởng.</summary>
        public decimal TargetValue { get; set; }
        /// <summary>Số phần thưởng đã cấp cho khách từ chương trình này.</summary>
        public int RewardIssuedCount { get; set; }
        /// <summary>Đơn hoàn thành gần nhất (mốc cập nhật tiến độ).</summary>
        public DateTime? LastAchievedAt { get; set; }

        public bool Reached => CurrentValue >= TargetValue;
    }
}
