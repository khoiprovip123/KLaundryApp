namespace Domain.Constants
{
    /// <summary>
    /// Trạng thái của giao dịch tài chính (Payment, Refund, Expense, OtherIncome).
    /// Không xóa vật lý giao dịch đã phát sinh — chỉ hủy (cancelled) để giữ audit trail.
    /// </summary>
    public static class FinanceEntryStatus
    {
        public const string Active = "active";
        public const string Cancelled = "cancelled";
    }
}
