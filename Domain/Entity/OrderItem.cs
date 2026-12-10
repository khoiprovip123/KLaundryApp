using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entity
{
    public class OrderItem : BaseEntity, ICompanyOwnedEntity
    {
        public string ServiceName { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Quantity { get; set; }
        public string UnitOfMeasure { get; set; } = ""; // Đơn vị tính: kg, cái, bộ, v.v.
        public bool IsWeightBased { get; set; }
        public float? WeightInKg { get; set; }
        public decimal TotalPrice { get; set; }
        public Guid OrderId { get; set; }
        public Order Order { get; set; }
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid ServiceId { get; private set; }
        public Service Service { get; set; }

        private OrderItem() { }


        public OrderItem(Guid serviceId, string serviceName, decimal unitPrice, decimal quantity, string? unitOfMeasure, decimal totalPrice, bool isWeightBased, float weightInKg)
        {
            ServiceId = serviceId;
            ServiceName = serviceName;
            UnitPrice = unitPrice;
            Quantity = quantity;
            UnitOfMeasure = unitOfMeasure ?? null;
            TotalPrice = totalPrice;
            IsWeightBased = isWeightBased;
            WeightInKg = weightInKg;
        }

        public void UpdateDetails(decimal quantity, decimal unitPrice, decimal totalPrice, float? weightInKg)
        {
            Quantity = quantity;
            UnitPrice = unitPrice;
            TotalPrice = totalPrice;

            if (weightInKg.HasValue)
            {
                WeightInKg = weightInKg;
            }
        }

        /// <summary>
        /// Tiền tối thiểu của dịch vụ (mốc cảnh báo khi thành tiền nhỏ hơn — mỗi nhân viên giặt chỉ chạy 1 máy, rất tốn kém).
        /// Ưu tiên MinimumPrice; nếu null thì sàn = MinimumWeight × đơn giá item.
        /// Trả 0 nếu dịch vụ không tính theo kg hoặc chưa cấu hình sàn.
        /// </summary>
        public static decimal MinimumChargeFor(Service service, decimal unitPrice)
        {
            if (service == null || !service.IsWeightBased)
                return 0;
            if (service.MinimumPrice.HasValue)
                return service.MinimumPrice.Value;
            return service.MinimumWeight is > 0 ? service.MinimumWeight.Value * unitPrice : 0;
        }
    }
}
