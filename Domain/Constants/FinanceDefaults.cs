namespace Domain.Constants
{
    /// <summary>Danh mục thu/chi mặc định khi tạo cửa hàng mới (chủ tiệm thêm/sửa/ẩn sau đó).</summary>
    public static class FinanceDefaults
    {
        public static readonly string[] DefaultExpenseCategories =
        {
            "Thuê mặt bằng", "Điện", "Nước", "Hóa chất / nước giặt", "Bao bì, túi, móc, vật tư",
            "Lương và phụ cấp", "Bảo trì máy giặt / sấy", "Vận chuyển / giao nhận",
            "Marketing / quảng cáo", "Chi phí khác"
        };

        public static readonly string[] DefaultIncomeCategories =
        {
            "Bồi thường", "Thanh lý vật dụng", "Thu khác"
        };
    }
}
