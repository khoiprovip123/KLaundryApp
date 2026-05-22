namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Lưu danh sách tenant trong Shared DB.
    /// </summary>
    public class TenantEntity
    {
        /// <summary>Định danh duy nhất, dùng làm subdomain/header. VD: "nhakhoa"</summary>
        public string Id { get; set; } = default!;

        /// <summary>Tên hiển thị của tenant. VD: "Nha Khoa ABC"</summary>
        public string Name { get; set; } = default!;

        /// <summary>Hostname/subdomain duy nhất. VD: "nhakhoa.domain.com"</summary>
        public string Hostname { get; set; } = default!;

        /// <summary>Connection string trỏ đến database riêng của tenant.</summary>
        public string ConnectionString { get; set; } = default!;

        /// <summary>Đã khởi tạo database và seed data chưa.</summary>
        public bool IsInitialized { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
