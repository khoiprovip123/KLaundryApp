using System;

namespace Domain.Entity
{
    /// <summary>
    /// Loại dịch vụ (Giặt/Sấy/Hấp ủi/…) — người dùng tự CRUD, dùng để nhóm dịch vụ trên UI tạo đơn.
    /// Mỗi cửa hàng có danh sách riêng (company-owned).
    /// </summary>
    public class ServiceCategory : BaseEntity, ICompanyOwnedEntity
    {
        public string Name { get; set; } = string.Empty;
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public bool Active { get; set; } = true;

        public void UpdateDetails(string name, bool active)
        {
            Name = name;
            Active = active;
        }
    }
}
