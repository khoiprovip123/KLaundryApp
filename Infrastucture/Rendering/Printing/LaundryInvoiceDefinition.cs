using System;
using System.Collections.Generic;
using Application.Printing.Abstractions;
using Domain.Constants;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Định nghĩa loại tài liệu "laundry_invoice". Thêm loại mới = tạo definition + provider
/// tương tự và đăng ký DI; renderer/editor/print service không cần sửa.
/// </summary>
public sealed class LaundryInvoiceDefinition : IPrintDocumentDefinition
{
    public const string CodeValue = "laundry_invoice";

    private readonly LaundryInvoiceDataProvider _provider;

    public LaundryInvoiceDefinition(LaundryInvoiceDataProvider provider)
        => _provider = provider ?? throw new ArgumentNullException(nameof(provider));

    public string Code => CodeValue;
    public string Name => "Hóa đơn giặt ủi";
    public string Description => "Hóa đơn / phiếu nhận-giao đồ cho đơn hàng.";
    public Type ModelType => typeof(LaundryInvoicePrintModel);

    public IReadOnlyList<string> SupportedPaperCodes { get; } = new[]
    {
        PrintConstants.PaperCode.A4,
        PrintConstants.PaperCode.A5,
        PrintConstants.PaperCode.K80,
    };

    public IReadOnlyList<PrintFieldDescriptor> Fields { get; } = new[]
    {
        new PrintFieldDescriptor("o.company.name", "Tên cửa hàng", "string"),
        new PrintFieldDescriptor("o.company.phone", "SĐT cửa hàng", "string"),
        new PrintFieldDescriptor("o.company.address", "Địa chỉ cửa hàng", "string"),

        new PrintFieldDescriptor("o.customer.name", "Tên khách hàng", "string"),
        new PrintFieldDescriptor("o.customer.displayName", "Tên hiển thị khách hàng", "string"),
        new PrintFieldDescriptor("o.customer.phone", "SĐT khách hàng", "string"),
        new PrintFieldDescriptor("o.customer.address", "Địa chỉ khách hàng", "string"),

        new PrintFieldDescriptor("o.invoice.code", "Mã đơn", "string"),
        new PrintFieldDescriptor("o.invoice.title", "Tiêu đề phiếu", "string"),
        new PrintFieldDescriptor("o.invoice.orderDate", "Ngày đơn", "datetime"),
        new PrintFieldDescriptor("o.invoice.status", "Trạng thái đơn", "string"),
        new PrintFieldDescriptor("o.invoice.paymentStatus", "Trạng thái thanh toán", "string"),
        new PrintFieldDescriptor("o.invoice.notes", "Ghi chú", "string"),
        new PrintFieldDescriptor("o.invoice.totalAmount", "Tổng tiền", "decimal"),
        new PrintFieldDescriptor("o.invoice.paidAmount", "Đã thanh toán", "decimal"),
        new PrintFieldDescriptor("o.invoice.remainingAmount", "Còn lại", "decimal"),

        new PrintFieldDescriptor("o.lines", "Danh sách dòng (vòng lặp)", "array"),
        new PrintFieldDescriptor("o.lines[].index", "STT", "int"),
        new PrintFieldDescriptor("o.lines[].name", "Tên dịch vụ", "string"),
        new PrintFieldDescriptor("o.lines[].quantity", "Số lượng", "decimal"),
        new PrintFieldDescriptor("o.lines[].unit", "Đơn vị", "string"),
        new PrintFieldDescriptor("o.lines[].unitPrice", "Đơn giá", "decimal"),
        new PrintFieldDescriptor("o.lines[].totalPrice", "Thành tiền", "decimal"),
    };

    public IPrintDataProvider DataProvider => _provider;
}
