using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class FinanceCategoryDto
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; }
        public DateTime DateCreated { get; set; }

        /// <summary>Số giao dịch active phát sinh trong tháng hiện tại (để biết danh mục còn "sống").</summary>
        public int UsageCount { get; set; }
    }

    public class ExpenseDto
    {
        public Guid Id { get; set; }
        public string ExpenseCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime ExpenseDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Payee { get; set; }
        public string? Note { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CancelReason { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime DateCreated { get; set; }
    }

    public class OtherIncomeDto
    {
        public Guid Id { get; set; }
        public string IncomeCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime IncomeDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Source { get; set; }
        public string? Note { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CancelReason { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime DateCreated { get; set; }
    }

    /// <summary>Dòng giao dịch hợp nhất trong sổ thu/chi (từ Payment/Refund/Expense/OtherIncome).</summary>
    public class CashbookTransactionDto
    {
        public Guid Id { get; set; }

        /// <summary>"payment" | "refund" | "expense" | "other_income".</summary>
        public string SourceType { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;

        /// <summary>"in" | "out".</summary>
        public string Direction { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime OccurredAt { get; set; }
        /// <summary>Thời gian ghi nhận bản ghi — tiebreaker sắp xếp mới nhất khi OccurredAt trùng (dữ liệu cũ chỉ có ngày).</summary>
        public DateTime DateCreated { get; set; }
        public string Status { get; set; } = string.Empty;

        /// <summary>Lý do hủy (chỉ khác null với dòng đã hủy — hiển thị mờ trong sổ để đối soát).</summary>
        public string? CancelReason { get; set; }
        public string? CreatedByName { get; set; }

        /// <summary>Đơn hàng liên quan (nếu có).</summary>
        public Guid? OrderId { get; set; }
        public string? OrderCode { get; set; }

        /// <summary>Khách hàng liên quan (nếu có).</summary>
        public Guid? PartnerId { get; set; }
        public string? PartnerName { get; set; }
    }

    /// <summary>Tổng quan thu/chi theo bộ lọc thời gian. Đơn vị tiền VND.</summary>
    public class CashbookDashboardDto
    {
        /// <summary>Tổng thu từ thanh toán đơn hàng (payment hợp lệ).</summary>
        public decimal PaymentIncome { get; set; }
        public int PaymentCount { get; set; }

        /// <summary>Thu khác (OtherIncome hợp lệ).</summary>
        public decimal OtherIncome { get; set; }
        public int OtherIncomeCount { get; set; }

        /// <summary>Tổng chi (Expense hợp lệ).</summary>
        public decimal ExpenseTotal { get; set; }
        public int ExpenseCount { get; set; }

        /// <summary>Hoàn tiền (Refund hợp lệ).</summary>
        public decimal RefundTotal { get; set; }
        public int RefundCount { get; set; }

        /// <summary>Dòng tiền ròng = (thu đơn + thu khác) - (chi + hoàn tiền).</summary>
        public decimal NetFlow { get; set; }

        /// <summary>Chi theo danh mục.</summary>
        public List<CashbookCategoryTotal> ExpenseByCategory { get; set; } = new();

        /// <summary>Thu theo phương thức (payment + thu khác).</summary>
        public List<CashbookMethodTotal> IncomeByMethod { get; set; } = new();
    }

    public class CashbookCategoryTotal
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int Count { get; set; }
    }

    public class CashbookMethodTotal
    {
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int Count { get; set; }
    }

    /// <summary>Công nợ của một khách hàng.</summary>
    public class CustomerDebtDto
    {
        public Guid PartnerId { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public string PartnerRef { get; set; } = string.Empty;
        public string? Phone { get; set; }

        /// <summary>Tổng giá trị đơn hàng (sau giảm giá).</summary>
        public decimal TotalOrderValue { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalRefunded { get; set; }

        /// <summary>Còn phải thu = tổng đơn - đã thu + đã hoàn.</summary>
        public decimal Outstanding { get; set; }

        /// <summary>Các đơn còn nợ.</summary>
        public List<OutstandingOrderDto> OutstandingOrders { get; set; } = new();
    }

    public class OutstandingOrderDto
    {
        public Guid OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        public decimal NetTotal { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Residual { get; set; }
        public string? Status { get; set; }
    }
}
