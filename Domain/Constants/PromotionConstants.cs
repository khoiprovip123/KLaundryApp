namespace Domain.Constants
{
    /// <summary>Trạng thái chương trình khuyến mãi.</summary>
    public static class PromotionStatus
    {
        public const string Draft = "draft";
        public const string Active = "active";
        public const string Paused = "paused";
    }

    /// <summary>
    /// Loại điều kiện của promotion. Engine đánh giá theo type + các cột cấu hình tương ứng.
    /// Mở rộng: thêm type mới + validation + đánh giá trong engine — không sửa mô hình cũ.
    /// </summary>
    public static class PromotionConditionType
    {
        /// <summary>Đủ N đơn hoàn thành (điều kiện dịch vụ nếu chọn) — tích lũy liên tục, dùng cho 10+1.</summary>
        public const string OrderCount = "order_count";

        /// <summary>Đủ N lượt dùng 1 dịch vụ cụ thể (ConditionServiceId + ConditionCount).</summary>
        public const string ServiceUsage = "service_usage";

        /// <summary>Tổng chi tiêu đủ N tiền trong ConditionPeriodDays gần nhất (theo đơn hoàn thành).</summary>
        public const string SpendAmount = "spend_amount";

        /// <summary>Giảm giá tức thời: khách mới / đơn đầu tiên.</summary>
        public const string NewCustomer = "new_customer";

        /// <summary>Giảm giá tức thời: giá trị đơn tối thiểu (ConditionAmount).</summary>
        public const string OrderMinValue = "order_min_value";

        /// <summary>Giảm giá tức thời: áp dụng vào các ngày trong tuần (WeekDays "1,2,3", 1=Thứ 2).</summary>
        public const string DayOfWeek = "day_of_week";

        /// <summary>Voucher tháng sinh nhật (dựa ngày sinh của Partner).</summary>
        public const string Birthday = "birthday";
    }

    /// <summary>Loại phần thưởng của promotion.</summary>
    public static class PromotionRewardType
    {
        /// <summary>Giảm phần trăm đơn (RewardValue %, tối đa RewardMaxAmount).</summary>
        public const string PercentOff = "percent_off";

        /// <summary>Giảm số tiền cố định (RewardValue VND).</summary>
        public const string FixedAmountOff = "fixed_amount_off";

        /// <summary>Miễn phí một dịch vụ (RewardFreeServiceId), tối đa RewardMaxAmount hoặc RewardFreeMaxWeight kg.</summary>
        public const string FreeService = "free_service";

        /// <summary>Cấp điểm thưởng (RewardValue = số điểm, ghi vào loyalty ledger).</summary>
        public const string Points = "points";

        /// <summary>Voucher giảm tiền/giảm % cho đơn sau (khác rewards áp ngay trên đơn hiện tại).</summary>
        public const string Voucher = "voucher";
    }

    /// <summary>Trạng thái quyền lợi đã cấp cho khách.</summary>
    public static class RewardStatus
    {
        public const string Available = "available";
        public const string Used = "used";
        public const string Expired = "expired";
        public const string Revoked = "revoked";
    }
}
