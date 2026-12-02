using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entity
{
    public class Company : BaseEntity
    {
        /// <summary>
        /// Tên cửa hàng
        /// </summary>
        public string CompanyName { get; set; }
        /// <summary>
        /// Tên chủ sở hữu
        /// </summary>
        public string OwnerName { get; set; }
        public string Phone { get; set; }
        /// <summary>
        /// Ngày bắt đầu sử tạo và sử dụng dịch vụ
        /// </summary>
        public DateTime SubscriptionStartDate { get; set; }
        /// <summary>
        /// Ngày dự kiến hết hạn sử dụng dịch vụ
        /// </summary>
        public DateTime? PeriodLockDate { get; set; }
        public bool Active { get; set; }

        /// <summary>
        /// Cập nhật thông tin hồ sơ cửa hàng.
        /// </summary>
        public void UpdateInfo(string companyName, string ownerName, string phone,
            DateTime subscriptionStartDate, DateTime? periodLockDate, bool active)
        {
            CompanyName = companyName;
            OwnerName = ownerName;
            Phone = phone;
            SubscriptionStartDate = subscriptionStartDate;
            PeriodLockDate = periodLockDate;
            Active = active;
        }

        /// <summary>
        /// Ngừng hoạt động (soft delete) — tránh lỗi FK khi xóa cứng.
        /// </summary>
        public void Deactivate()
        {
            Active = false;
        }
    }
}
