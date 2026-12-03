using System;
using System.Collections.Generic;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Print DTO cho hóa đơn giặt ủi — chỉ chứa dữ liệu cần để in, không phải Domain/EF Entity.
/// Scriban truy cập dạng camelCase: o.company.name, o.invoice.totalAmount, o.lines[].name...
/// </summary>
public sealed class LaundryInvoicePrintModel
{
    public CompanyPrintModel Company { get; set; } = new();
    public CustomerPrintModel Customer { get; set; } = new();
    public InvoicePrintModel Invoice { get; set; } = new();
    public List<LinePrintModel> Lines { get; set; } = new();
}

public sealed class CompanyPrintModel
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public sealed class CustomerPrintModel
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public sealed class InvoicePrintModel
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
}

public sealed class LinePrintModel
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}
