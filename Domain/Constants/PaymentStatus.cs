namespace Domain.Constants
{
    /// <summary>
    /// Trạng thái thanh toán của Order. Canonical là lowercase (khớp cách FE so sánh
    /// case-insensitive và dữ liệu cũ "Paid"/"Đã thanh toán" vẫn đọc được).
    /// </summary>
    public static class PaymentStatus
    {
        public const string Paid = "paid";
        public const string PartiallyPaid = "partially_paid";
        public const string Unpaid = "unpaid";
    }
}
