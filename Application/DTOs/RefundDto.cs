using System;

namespace Application.DTOs
{
    public class RefundDto
    {
        public Guid Id { get; set; }
        public string RefundCode { get; set; } = string.Empty;
        public Guid OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public Guid? PartnerId { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime? RefundDate { get; set; }
        public string? Reason { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CreatedByName { get; set; }
        public DateTime DateCreated { get; set; }
    }
}
