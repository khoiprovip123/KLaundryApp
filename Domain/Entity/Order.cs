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
            Residual = TotalPrice - PaidAmount;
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
