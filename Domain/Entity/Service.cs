using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entity
{
    public class Service : BaseEntity, ICompanyOwnedEntity
    {
        public string Name { get; set; }
        public decimal UnitPrice { get; set; }
        public string UnitOfMeasure { get; set; } = "kg"; // Đơn vị tính: kg, cái, bộ, v.v.
        public bool IsWeightBased { get; set; } = false; // Tính trên kg hay không
        public decimal? MinimumWeight { get; set; } // Khối lượng tối thiểu (kg)
        public decimal? MinimumPrice { get; set; } // Giá tối thiểu (VNĐ) - tự động điền trên FE, có thể tùy chỉnh khi tạo order
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public bool Active { get; set; }
        public string Description{ get; set; }
        public string DefaultCode { get; set; }

        /// <summary>Ảnh preset của app (tên file trong assets/image-service). Null = dùng icon mặc định.</summary>
        public string? ImageName { get; set; }

        /// <summary>Loại dịch vụ (người dùng tự CRUD trong cửa hàng). Null = chưa phân loại.</summary>
        public Guid? CategoryId { get; set; }
        public ServiceCategory? Category { get; set; }

        /// <summary>Ghim dịch vụ hay dùng — hiển thị đầu trang tạo đơn.</summary>
        public bool IsPinned { get; set; }

        /// <summary>Đặt/ bỏ ghim dịch vụ.</summary>
        public void SetPinned(bool pinned) => IsPinned = pinned;

        /// <summary>
        /// Cập nhật thông tin dịch vụ (không đổi DefaultCode).
        /// </summary>
        public void UpdateDetails(
            string name,
            decimal unitPrice,
            string unitOfMeasure,
            bool isWeightBased,
            decimal? minimumWeight,
            decimal? minimumPrice,
            string? description,
            Guid? categoryId = null,
            string? imageName = null)
        {
            Name = name;
            UnitPrice = unitPrice;
            UnitOfMeasure = unitOfMeasure ?? "kg";
            IsWeightBased = isWeightBased;
            MinimumWeight = minimumWeight;
            MinimumPrice = minimumPrice;
            Description = description ?? string.Empty;
            CategoryId = categoryId;
            ImageName = imageName;
        }

        public void SetActive(bool active) => Active = active;

        public void Deactivate() => Active = false;

    }
}
