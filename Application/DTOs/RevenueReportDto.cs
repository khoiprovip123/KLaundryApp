using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class RevenueReportDto
    {
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }

        /// <summary>Doanh thu gộp: tổng giá trị dịch vụ TRƯỚC giảm giá (Σ Order.TotalPrice).</summary>
        public decimal TotalRevenue { get; set; }

        /// <summary>Tổng giảm giá khuyến mãi/voucher đã áp lên các đơn trong kỳ.</summary>
        public decimal TotalDiscount { get; set; }

        /// <summary>Doanh thu thuần = TotalRevenue - TotalDiscount (Σ Order.NetTotal).</summary>
        public decimal TotalNetRevenue { get; set; }

        /// <summary>Tiền đã thu của các đơn trong kỳ (Σ Order.PaidAmount, theo allocations active). Khác dòng tiền thực thu trong kỳ — xem /reports/cashflow.</summary>
        public decimal TotalCollected { get; set; }

        /// <summary>Tổng đã hoàn trả khách cho các đơn trong kỳ.</summary>
        public decimal TotalRefunded { get; set; }

        public int TotalOrders { get; set; }

        /// <summary>Còn phải thu = Σ Order.Residual (net sau KM - đã thu + đã hoàn).</summary>
        public decimal TotalDebt { get; set; }

        public List<RevenueByServiceDto> RevenueByService { get; set; } = new List<RevenueByServiceDto>();
        public List<RevenueByCustomerDto> RevenueByCustomer { get; set; } = new List<RevenueByCustomerDto>();
        public List<DailyRevenueDetailDto> DailyDetails { get; set; } = new List<DailyRevenueDetailDto>();
    }

    public class RevenueByServiceDto
    {
        public Guid ServiceId { get; set; }
        public string ServiceName { get; set; }
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public decimal Quantity { get; set; }
    }

    public class RevenueByCustomerDto
    {
        public Guid PartnerId { get; set; }
        public string PartnerName { get; set; }
        public string PartnerDisplayName { get; set; }
        public decimal Revenue { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DebtAmount { get; set; }
        public int OrderCount { get; set; }
    }

    public class DailyRevenueDetailDto
    {
        public DateTime Date { get; set; }

        /// <summary>Doanh thu gộp trong ngày (trước giảm giá).</summary>
        public decimal Revenue { get; set; }
        public decimal DiscountAmount { get; set; }

        /// <summary>Doanh thu thuần trong ngày = Revenue - DiscountAmount.</summary>
        public decimal NetRevenue { get; set; }

        /// <summary>Tiền đã thu của các đơn tạo trong ngày (không phải dòng tiền trong ngày).</summary>
        public decimal PaidAmount { get; set; }
        public int OrderCount { get; set; }
        public int PaidOrders { get; set; }
        public int DebtOrders { get; set; }
    }

    /// <summary>Dòng tiền thu/chi trong một ngày. Thu = thanh toán đơn + thu khác; Chi = khoản chi + hoàn tiền.</summary>
    public class DailyCashflowDto
    {
        public DateTime Date { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
    }
}

