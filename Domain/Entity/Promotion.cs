using Domain.Constants;
using Domain.Interfaces;
using System;
using System.Linq;

namespace Domain.Entity
{
    /// <summary>
    /// Chương trình khuyến mãi = Điều kiện + Phần thưởng + Quy tắc + Thời hạn.
    /// Cấu hình bằng các cột typed (một Promotion = một điều kiện + một phần thưởng);
    /// mở rộng bằng cách thêm PromotionConditionType/RewardType + logic trong entity này.
    /// </summary>
    public class Promotion : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = PromotionStatus.Draft;

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // ─── Điều kiện ───
        /// <summary>Constants.PromotionConditionType.</summary>
        public string ConditionType { get; set; } = string.Empty;

        /// <summary>Số lượt/ngưỡng số đếm (OrderCount, ServiceUsage).</summary>
        public int? ConditionCount { get; set; }

        /// <summary>Ngưỡng tiền (SpendAmount, OrderMinValue).</summary>
        public decimal? ConditionAmount { get; set; }

        /// <summary>Chu kỳ tính theo ngày lùi từ hiện tại (SpendAmount). Null = không giới hạn.</summary>
        public int? ConditionPeriodDays { get; set; }

        /// <summary>Dịch vụ điều kiện (ServiceUsage, hoặc giới hạn dịch vụ tính lượt cho OrderCount).</summary>
        public Guid? ConditionServiceId { get; set; }
        public Service? ConditionService { get; set; }

        /// <summary>Các ngày trong tuần áp dụng (DayOfWeek): "1,2,3" — 1=Thứ 2 … 7=Chủ nhật.</summary>
        public string? WeekDays { get; set; }

        /// <summary>Chỉ khách mới / đơn đầu tiên (NewCustomer).</summary>
        public bool IsNewCustomerOnly { get; set; }

        /// <summary>Chỉ trong tháng sinh nhật của khách (Birthday).</summary>
        public bool IsBirthdayOnly { get; set; }

        /// <summary>Khối lượng tối thiểu của đơn (kg) nếu cấu hình.</summary>
        public decimal? MinWeight { get; set; }

        // ─── Quy tắc áp dụng chung ───
        /// <summary>Giá trị đơn tối thiểu để promotion có hiệu lực.</summary>
        public decimal? MinOrderAmount { get; set; }

        /// <summary>Giới hạn số lần nhận thưởng trên mỗi khách. Null = không giới hạn.</summary>
        public int? PerCustomerLimit { get; set; }

        /// <summary>Tự động áp dụng khi điều kiện thỏa (đưa vào trình chọn thủ công nếu false).</summary>
        public bool AutoApply { get; set; } = true;

        /// <summary>Mặc định không cộng dồn: một đơn chỉ nhận 1 promotion discount không stackable.</summary>
        public bool Stackable { get; set; }

        // ─── Phần thưởng ───
        /// <summary>Constants.PromotionRewardType.</summary>
        public string RewardType { get; set; } = string.Empty;

        /// <summary>% giảm (PercentOff), số tiền (FixedAmountOff/Voucher), số điểm (Points).</summary>
        public decimal RewardValue { get; set; }

        /// <summary>Giảm tối đa (PercentOff); giá trị voucher (Voucher nếu khác RewardValue).</summary>
        public decimal? RewardMaxAmount { get; set; }

        /// <summary>Dịch vụ được miễn phí (FreeService).</summary>
        public Guid? RewardFreeServiceId { get; set; }
        public Service? RewardFreeService { get; set; }

        /// <summary>Giới hạn kg miễn phí (FreeService).</summary>
        public decimal? RewardFreeMaxWeight { get; set; }

        /// <summary>Hạn sử dụng của reward/voucher cấp ra (số ngày).</summary>
        public int? RewardValidityDays { get; set; }

        /// <summary>Sau khi cấp milestone reward, tiếp tục chu kỳ tích lũy mới (10+1 lặp lại).</summary>
        public bool RepeatCycle { get; set; } = true;

        public bool IsInstant()
            => ConditionType is PromotionConditionType.NewCustomer
                       or PromotionConditionType.OrderMinValue
                       or PromotionConditionType.DayOfWeek;

        public bool IsMilestone()
            => ConditionType is PromotionConditionType.OrderCount
                       or PromotionConditionType.ServiceUsage
                       or PromotionConditionType.SpendAmount
                       or PromotionConditionType.Birthday;

        /// <summary>Đang trong thời hạn và trạng thái cho phép áp dụng/cấp thưởng mới.</summary>
        public bool IsCurrentlyActive(DateTime now)
        {
            if (Status != PromotionStatus.Active) return false;
            if (StartDate.HasValue && now < StartDate.Value) return false;
            if (EndDate.HasValue && now > EndDate.Value.AddDays(1)) return false;
            return true;
        }

        /// <summary>Kiểm tra ngày trong tuần (1=Thứ 2 … 7=Chủ nhật).</summary>
        public bool MatchesDayOfWeek(DateTime now)
        {
            if (string.IsNullOrWhiteSpace(WeekDays)) return true;
            var isoDay = ((int)now.DayOfWeek == 0) ? 7 : (int)now.DayOfWeek;
            return WeekDays.Split(',').Select(s => s.Trim()).Contains(isoDay.ToString());
        }

        /// <summary>
        /// Tính số tiền giảm tức thời cho một đơn. Trả null nếu điều kiện không thỏa.
        /// Input đã lọc theo eligible services. Không vượt total.
        /// </summary>
        public decimal? EvaluateInstantDiscount(
            decimal orderTotal,
            bool isNewCustomer,
            decimal totalWeightKg,
            DateTime now)
        {
            if (!IsInstant() || !IsCurrentlyActive(now)) return null;
            if (MinOrderAmount.HasValue && orderTotal < MinOrderAmount.Value) return null;
            if (MinWeight.HasValue && totalWeightKg < MinWeight.Value) return null;

            switch (ConditionType)
            {
                case PromotionConditionType.NewCustomer:
                    // Loại điều kiện "khách mới" luôn yêu cầu khách chưa có đơn hoàn thành.
                    if (!isNewCustomer) return null;
                    break;
                case PromotionConditionType.OrderMinValue:
                    if (!ConditionAmount.HasValue || orderTotal < ConditionAmount.Value) return null;
                    break;
                case PromotionConditionType.DayOfWeek:
                    if (!MatchesDayOfWeek(now)) return null;
                    break;
                default:
                    return null;
            }

            var discount = CalcReward(orderTotal);
            if (discount <= 0) return null;
            return Math.Min(discount, orderTotal);
        }

        /// <summary>Tính số tiền giảm theo reward type (không kiểm điều kiện).</summary>
        public decimal CalcReward(decimal orderTotal)
        {
            switch (RewardType)
            {
                case PromotionRewardType.PercentOff:
                    if (RewardValue <= 0 || RewardValue > 100) return 0;
                    var pct = orderTotal * RewardValue / 100m;
                    return RewardMaxAmount.HasValue ? Math.Min(pct, RewardMaxAmount.Value) : pct;
                case PromotionRewardType.FixedAmountOff:
                case PromotionRewardType.Voucher:
                    return Math.Max(0, Math.Min(RewardValue, orderTotal));
                case PromotionRewardType.FreeService:
                    // Số tiền giảm tương ứng do handler truyền vào qua rewardAmount khi dùng reward;
                    // còn CalcReward của promotion chỉ dùng khi auto-apply free-service (hiếm).
                    return 0;
                default:
                    return 0;
            }
        }

        /// <summary>Kiểm tra đủ điều kiện theo cấu hình hoàn chỉnh trước khi kích hoạt.</summary>
        public void Activate()
        {
            if (string.IsNullOrWhiteSpace(Name))
                throw new InvalidOperationException("Tên chương trình không được để trống.");
            if (string.IsNullOrWhiteSpace(ConditionType))
                throw new InvalidOperationException("Chưa chọn điều kiện.");
            if (string.IsNullOrWhiteSpace(RewardType))
                throw new InvalidOperationException("Chưa chọn phần thưởng.");
            if (EndDate.HasValue && StartDate.HasValue && EndDate.Value < StartDate.Value)
                throw new InvalidOperationException("Ngày kết thúc không được trước ngày bắt đầu.");

            switch (ConditionType)
            {
                case PromotionConditionType.OrderCount:
                case PromotionConditionType.ServiceUsage:
                    if (!ConditionCount.HasValue || ConditionCount.Value <= 0)
                        throw new InvalidOperationException("Số lượt điều kiện phải lớn hơn 0.");
                    if (ConditionType == PromotionConditionType.ServiceUsage && !ConditionServiceId.HasValue)
                        throw new InvalidOperationException("Phải chọn dịch vụ cho điều kiện theo lượt sử dụng dịch vụ.");
                    break;
                case PromotionConditionType.SpendAmount:
                    if (!ConditionAmount.HasValue || ConditionAmount.Value <= 0)
                        throw new InvalidOperationException("Mức chi tiêu điều kiện phải lớn hơn 0.");
                    break;
                case PromotionConditionType.OrderMinValue:
                    if (!ConditionAmount.HasValue || ConditionAmount.Value <= 0)
                        throw new InvalidOperationException("Giá trị đơn tối thiểu phải lớn hơn 0.");
                    break;
                case PromotionConditionType.NewCustomer:
                case PromotionConditionType.DayOfWeek:
                case PromotionConditionType.Birthday:
                    break;
                default:
                    throw new InvalidOperationException("Loại điều kiện không được hỗ trợ.");
            }

            switch (RewardType)
            {
                case PromotionRewardType.PercentOff:
                    if (RewardValue <= 0 || RewardValue > 100)
                        throw new InvalidOperationException("Phần trăm giảm phải trong khoảng (0, 100].");
                    break;
                case PromotionRewardType.FixedAmountOff:
                case PromotionRewardType.Voucher:
                case PromotionRewardType.Points:
                    if (RewardValue <= 0)
                        throw new InvalidOperationException("Giá trị phần thưởng phải lớn hơn 0.");
                    break;
                case PromotionRewardType.FreeService:
                    if (!RewardFreeServiceId.HasValue)
                        throw new InvalidOperationException("Phải chọn dịch vụ được miễn phí.");
                    break;
                default:
                    throw new InvalidOperationException("Loại phần thưởng không được hỗ trợ.");
            }

            Status = PromotionStatus.Active;
        }

        public void Pause()
        {
            if (Status != PromotionStatus.Active)
                throw new InvalidOperationException("Chỉ có thể tạm dừng chương trình đang kích hoạt.");
            Status = PromotionStatus.Paused;
        }

        public void Resume() => Activate();

        public void UpdateDetails(
            string name, string? description, DateTime? startDate, DateTime? endDate,
            decimal? minOrderAmount, int? perCustomerLimit, bool autoApply, bool stackable)
        {
            if (Status == PromotionStatus.Active)
                throw new InvalidOperationException("Chương trình đang kích hoạt — hãy tạm dừng trước khi sửa.");
            Name = name;
            Description = description;
            StartDate = startDate;
            EndDate = endDate;
            MinOrderAmount = minOrderAmount;
            PerCustomerLimit = perCustomerLimit;
            AutoApply = autoApply;
            Stackable = stackable;
        }
    }
}
