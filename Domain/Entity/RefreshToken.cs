using System;

namespace Domain.Entity
{
    /// <summary>
    /// Refresh token dùng 1 lần (rotate) cho Admin và App login.
    /// TokenType: "admin" | "app"
    /// </summary>
    public class RefreshToken : BaseEntity
    {
        public string Token { get; set; } = string.Empty;
        public string TokenType { get; set; } = "app";
        public string UserId { get; set; } = string.Empty;
        public Guid? CompanyId { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }

        public bool IsActive => RevokedAt == null && ExpiresAt > DateTime.UtcNow;
    }
}
