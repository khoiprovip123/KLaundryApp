using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Cấu hình loyalty của cửa hàng (một company = một chương trình đang hiệu lực).
    /// Mỗi 10.000đ thực thu đủ điều kiện = 1 điểm (PointsPerUnit), đổi 1 điểm = PointValue vnđ.
    /// </summary>
    public class LoyaltyProgram : BaseEntity, ICompanyOwnedEntity
    {
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; } = true;

        /// <summary>Số tiền (VND) thực thu để được 1 điểm. &gt; 0. Ví dụ 10000.</summary>
        public decimal PointsPerUnit { get; set; } = 10000m;

        /// <summary>Giá trị quy đổi khi đổi điểm (VND/điểm). &gt; 0. Ví dụ 1000.</summary>
        public decimal PointValue { get; set; } = 1000m;

        /// <summary>Cộng điểm khi đơn Delivered hay khi đã thanh toán đủ (Constants.LoyaltyAwardPolicy).</summary>
        public string AwardOn { get; set; } = Constants.LoyaltyAwardPolicy.OnDelivered;

        public void UpdateDetails(string name, decimal pointsPerUnit, decimal pointValue, string awardOn)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên chương trình không được để trống.");
            if (pointsPerUnit <= 0)
                throw new ArgumentException("Mức quy đổi điểm phải lớn hơn 0.");
            if (pointValue <= 0)
                throw new ArgumentException("Giá trị điểm phải lớn hơn 0.");
            if (awardOn != Constants.LoyaltyAwardPolicy.OnDelivered && awardOn != Constants.LoyaltyAwardPolicy.OnPaidFull)
                throw new ArgumentException("Chính sách cộng điểm không hợp lệ.");

            Name = name.Trim();
            PointsPerUnit = pointsPerUnit;
            PointValue = pointValue;
            AwardOn = awardOn;
        }

        /// <summary>Số điểm được cộng từ số tiền thực thu đủ điều kiện (làm tròn xuống).</summary>
        public int CalcPoints(decimal eligibleAmount)
        {
            if (eligibleAmount <= 0 || PointsPerUnit <= 0) return 0;
            return (int)Math.Floor(eligibleAmount / PointsPerUnit);
        }
    }
}
