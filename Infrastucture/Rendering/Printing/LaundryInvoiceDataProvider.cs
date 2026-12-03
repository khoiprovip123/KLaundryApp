using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Orders.Abstractions;
using Application.Printing.Abstractions;
using LHK.Share.Exceptions;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Chuẩn bị dữ liệu in hóa đơn từ OrderReadService (đã áp tenant filter).
/// Không truyền Entity/DbContext cho Scriban; mapping sang Print DTO.
/// </summary>
public sealed class LaundryInvoiceDataProvider : IPrintDataProvider
{
    private readonly IOrderReadService _orderReadService;

    public LaundryInvoiceDataProvider(IOrderReadService orderReadService)
        => _orderReadService = orderReadService ?? throw new ArgumentNullException(nameof(orderReadService));

    public async Task<object?> GetDataAsync(Guid? recordId, string? variant, CancellationToken cancellationToken)
    {
        // Preview không kèm bản ghi → dữ liệu mẫu (không truy vấn DB).
        if (!recordId.HasValue)
            return Sample();

        var data = await _orderReadService.GetOrderPrintDataAsync(recordId.Value, cancellationToken);
        if (data == null)
            throw new UserFriendlyException("Đơn hàng không tồn tại hoặc không thuộc cửa hàng của bạn.");

        var lines = data.Items.Select((item, index) => new LinePrintModel
        {
            Index = index + 1,
            Name = item.ServiceName ?? string.Empty,
            Quantity = item.Quantity,
            Unit = item.UnitOfMeasure ?? string.Empty,
            UnitPrice = item.UnitPrice,
            TotalPrice = item.TotalPrice != 0 ? item.TotalPrice : item.Quantity * item.UnitPrice,
        }).ToList();

        var total = data.TotalAmount != 0 ? data.TotalAmount : lines.Sum(l => l.TotalPrice);

        return new LaundryInvoicePrintModel
        {
            Company = new CompanyPrintModel
            {
                Name = data.CompanyName ?? string.Empty,
                Phone = data.CompanyPhone ?? string.Empty,
                Address = data.CompanyAddress ?? string.Empty,
            },
            Customer = new CustomerPrintModel
            {
                Name = data.PartnerName ?? string.Empty,
                DisplayName = data.PartnerDisplayName ?? data.PartnerName ?? string.Empty,
                Phone = data.PartnerPhone ?? string.Empty,
                Address = data.PartnerAddress ?? string.Empty,
            },
            Invoice = new InvoicePrintModel
            {
                Code = data.OrderCode ?? string.Empty,
                Title = (variant ?? data.PrintType) == "Delivery" ? "PHIẾU GIAO ĐỒ" : "PHIẾU NHẬN ĐỒ",
                OrderDate = data.OrderDate,
                Status = data.Status ?? string.Empty,
                PaymentStatus = data.PaymentStatus ?? string.Empty,
                Notes = data.Notes ?? string.Empty,
                TotalAmount = total,
                PaidAmount = data.PaidAmount,
                RemainingAmount = total - data.PaidAmount,
            },
            Lines = lines,
        };
    }

    public static LaundryInvoicePrintModel Sample() => new()
    {
        Company = new CompanyPrintModel
        {
            Name = "Tiệm Giặt Sạch 24h",
            Phone = "0909 090 909",
            Address = "12 Nguyễn Huệ, Quận 1, TP.HCM",
        },
        Customer = new CustomerPrintModel
        {
            Name = "Nguyễn Văn A",
            DisplayName = "Anh A",
            Phone = "0912 345 678",
            Address = "45 Lê Lợi, Quận 1, TP.HCM",
        },
        Invoice = new InvoicePrintModel
        {
            Code = "HD000123",
            Title = "PHIẾU NHẬN ĐỒ",
            OrderDate = DateTime.UtcNow,
            Status = "Received",
            PaymentStatus = "Unpaid",
            Notes = "Giao sau 18h.",
            TotalAmount = 250_000m,
            PaidAmount = 100_000m,
            RemainingAmount = 150_000m,
        },
        Lines = new()
        {
            new LinePrintModel { Index = 1, Name = "Giặt sấy theo kg", Quantity = 5, Unit = "kg", UnitPrice = 30_000m, TotalPrice = 150_000m },
            new LinePrintModel { Index = 2, Name = "Áo vest (giặt khô)", Quantity = 1, Unit = "cái", UnitPrice = 100_000m, TotalPrice = 100_000m },
        },
    };
}
