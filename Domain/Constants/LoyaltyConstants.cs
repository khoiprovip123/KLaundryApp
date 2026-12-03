namespace Domain.Constants
{
    /// <summary>
    /// Loại giao dịch trong loyalty ledger. Mọi thay đổi điểm/lượt phải ghi ledger,
    /// không sửa trực tiếp số dư.
    /// </summary>
    public static class LoyaltyTransactionType
    {
        /// <summary>Cộng lượt giặt (từ đơn hoàn thành).</summary>
        public const string EarnWash = "earn_wash";

        /// <summary>Cộng điểm (theo thực thu đủ điều kiện).</summary>
        public const string EarnPoints = "earn_points";

        /// <summary>Đổi điểm lấy voucher/giảm tiền.</summary>
        public const string RedeemPoints = "redeem_points";

        /// <summary>Điều chỉnh thủ công (cộng/trừ, bắt buộc lý do + quyền riêng).</summary>
        public const string Adjust = "adjust";

        /// <summary>Giao dịch đảo (khi đơn hủy/xóa sau khi đã cộng).</summary>
        public const string Reversal = "reversal";
    }

    /// <summary>
    /// Chính sách tính điểm: cộng khi đơn hoàn thành (Delivered) hoặc khi đã thanh toán đủ.
    /// </summary>
    public static class LoyaltyAwardPolicy
    {
        public const string OnDelivered = "delivered";
        public const string OnPaidFull = "paid_full";
    }
}
