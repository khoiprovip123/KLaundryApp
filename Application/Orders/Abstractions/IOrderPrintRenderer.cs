using System;
using Application.DTOs;

namespace Application.Orders.Abstractions
{
    /// <summary>
    /// Render HTML in đơn hàng từ template (placeholder {{...}}) + dữ liệu. Logic ở Infrastructure.
    /// </summary>
    public interface IOrderPrintRenderer
    {
        string Render(string htmlTemplate, OrderPrintDto data, string? cssStyles);
    }
}
