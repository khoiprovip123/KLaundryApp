using Domain.Interfaces;
using System;

namespace Domain.Entity
{
    /// <summary>
    /// Danh mục thu/chi của cửa hàng. Không xóa vật lý danh mục đã có giao dịch — chỉ ngừng sử dụng.
    /// </summary>
    public class FinanceCategory : BaseEntity, ICompanyOwnedEntity
    {
        /// <summary>"expense" | "income".</summary>
        public string Kind { get; set; } = "expense";
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; } = true;

        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public void UpdateDetails(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên danh mục không được để trống.");
            Name = name.Trim();
        }

        public void SetActive(bool active) => Active = active;
    }
}
