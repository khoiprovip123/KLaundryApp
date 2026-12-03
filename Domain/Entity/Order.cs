using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entity
{
    public class Order : BaseEntity, IAggregateRoot, ICompanyOwnedEntity
    {
        public ICollection<OrderItem>? OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<PaymentOrder> PaymentOrders { get; set; } = new List<PaymentOrder>();

        public string Code { get; set; }
        public Guid? PartnerId { get; set; }
        public Partner Partner { get; set; }
        public string? AddressText { get; set; }

        public DateTime? RequestedPickupTime { get; set; }
        public DateTime? ReceivedTime { get; set; }

        public string? Status { get; set; }
        public string? PaymentStatus { get; set; }

        public decimal TotalPrice { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Residual { get; set; }

        /// <summary>Tổng giảm giá áp lên đơn (promotion/voucher/reward đã redeem). Giá trị sau giảm là căn tính điểm/chi tiêu.</summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>Nguồn giảm giá (ghi chú để truy vết, vd tên promotion/voucher).</summary>
        public string? DiscountNote { get; set; }

        /// <summary>Tổng đã hoàn lại khách cho đơn này.</summary>
        public decimal RefundedAmount { get; set; }

        /// <summary>Giá trị đơn sau giảm giá.</summary>
        public decimal NetTotal => TotalPrice - DiscountAmount;

        public string? Notes { get; set; }
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }

        public Order(string code, Guid? partnerId, string? addressText, DateTime? requestedPickupTime, DateTime? receivedTime, string? status, string? paymentStatus, string? notes)
        {
            Code = code;
            PartnerId = partnerId;
            AddressText = addressText;
            RequestedPickupTime = requestedPickupTime;
            ReceivedTime = receivedTime;
            Status = status;
            PaymentStatus = paymentStatus;
            Notes = notes;
        }

        public void AddItem(OrderItem item)
        {
            item.OrderId = Id;
            OrderItems ??= new List<OrderItem>();
            OrderItems.Add(item);
            RecalculateAmounts();
        }

        public void RecalculateAmounts()
        {
            TotalPrice = OrderItems?.Sum(x => x.TotalPrice) ?? 0;
            PaidAmount = PaymentOrders?.Sum(x => x.AmountAllocated) ?? 0;
            Residual = NetTotal - PaidAmount + RefundedAmount;
        }

        public void RecalculatePaymentStatus()
        {
            PaymentStatus = Residual <= 0
                ? Constants.PaymentStatus.Paid
                : (PaidAmount > 0 ? Constants.PaymentStatus.PartiallyPaid : Constants.PaymentStatus.Unpaid);
        }

        public void ChangeStatus(string status, DateTime now, string receivedStatus)
        {
            Status = status;
            if (status == receivedStatus && ReceivedTime == null)
            {
                ReceivedTime = now;
            }
        }

        public void ApplyPayment(Payment payment, decimal amount)
        {
            var paymentOrder = new PaymentOrder
            {
                OrderId = Id,
                PaymentId = payment.Id,
                AmountAllocated = amount
            };

            PaymentOrders ??= new List<PaymentOrder>();
            PaymentOrders.Add(paymentOrder);
            payment.PaymentOrders ??= new List<PaymentOrder>();
            payment.PaymentOrders.Add(paymentOrder);

            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        public void RollbackPaymentAllocation(Guid paymentId, decimal amount)
        {
            PaymentOrders ??= new List<PaymentOrder>();
            PaymentOrders.Add(new PaymentOrder
            {
                OrderId = Id,
                PaymentId = paymentId,
                AmountAllocated = -amount
            });

            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        /// <summary>Áp giảm giá promotion/voucher lên đơn (tối đa bằng TotalPrice).</summary>
        public void ApplyDiscount(decimal amount, string? sourceNote)
        {
            if (amount < 0)
                throw new InvalidOperationException("Số tiền giảm giá không được âm.");
            if (DiscountAmount + amount > TotalPrice)
                throw new InvalidOperationException("Tổng giảm giá không được vượt giá trị đơn hàng.");

            DiscountAmount += amount;
            if (!string.IsNullOrWhiteSpace(sourceNote))
                DiscountNote = string.IsNullOrWhiteSpace(DiscountNote) ? sourceNote : $"{DiscountNote}; {sourceNote}";
            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        /// <summary>Gỡ giảm giá (khi đảo usage của promotion trên đơn bị hủy/xóa).</summary>
        public void RemoveDiscount(decimal amount, string? sourceNote)
        {
            DiscountAmount = Math.Max(0, DiscountAmount - amount);
            if (!string.IsNullOrWhiteSpace(sourceNote))
                DiscountNote = string.IsNullOrWhiteSpace(DiscountNote) ? sourceNote : $"{DiscountNote}; [đảo] {sourceNote}";
            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        /// <summary>Ghi nhận hoàn tiền cho khách trên đơn này (đã validate cap ở tầng use case).</summary>
        public void ApplyRefund(decimal amount)
        {
            if (amount <= 0)
                throw new InvalidOperationException("Số tiền hoàn phải lớn hơn 0.");
            RefundedAmount += amount;
            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        /// <summary>Đảo khi hủy bản ghi hoàn tiền.</summary>
        public void ReverseRefund(decimal amount)
        {
            if (amount <= 0)
                throw new InvalidOperationException("Số tiền đảo hoàn phải lớn hơn 0.");
            RefundedAmount = Math.Max(0, RefundedAmount - amount);
            RecalculateAmounts();
            RecalculatePaymentStatus();
        }

        /// <summary>
        /// Gỡ toàn bộ allocation của một payment (dùng khi xoá phiếu thu),
        /// sau đó tính lại số tiền và trạng thái thanh toán.
        /// </summary>
        public void RemovePaymentAllocations(Guid paymentId)
        {
            if (PaymentOrders == null || PaymentOrders.Count == 0)
                return;

            var allocations = PaymentOrders.Where(po => po.PaymentId == paymentId).ToList();
            foreach (var allocation in allocations)
            {
                PaymentOrders.Remove(allocation);
            }

            RecalculateAmounts();
            RecalculatePaymentStatus();
        }
    }
}
