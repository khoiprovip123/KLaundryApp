using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Tài khoản tích lũy của khách hàng: số dư điểm + tổng lượt giặt.
    /// Chỉ được thay đổi qua LoyaltyTransaction (ledger) — không sửa trực tiếp số dư.
    /// </summary>
    public class LoyaltyAccount : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid PartnerId { get; set; }
        public Partner Partner { get; set; }

        public int PointsBalance { get; set; }
        public int WashCount { get; set; }

        /// <summary>Áp giao dịch ledger (delta có thể âm). Không cho số dư âm.</summary>
        public void ApplyTransaction(int pointsDelta, int washDelta)
        {
            if (PointsBalance + pointsDelta < 0)
                throw new InvalidOperationException("Số dư điểm không đủ.");
            if (WashCount + washDelta < 0)
                throw new InvalidOperationException("Số lượt giặt không thể âm.");

            PointsBalance += pointsDelta;
            WashCount += washDelta;
        }
    }
}
