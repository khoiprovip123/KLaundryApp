using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Application.DTOs;
using Application.Orders.Abstractions;

namespace Infrastucture.Rendering
{
    /// <summary>
    /// Logic render template in đơn hàng — move nguyên verbatim từ RenderOrderPrintQueryHandler,
    /// giữ nguyên output HTML (placeholder, items table, format tiền, inject CSS).
    /// </summary>
    public class OrderPrintRenderer : IOrderPrintRenderer
    {
        public string Render(string htmlTemplate, OrderPrintDto data, string? cssStyles)
        {
            if (string.IsNullOrEmpty(htmlTemplate))
            {
                return "";
            }

            // Tạo dictionary với tất cả các placeholder
            var placeholders = new Dictionary<string, string>
            {
                // Company info
                { "{{companyName}}", data.CompanyName ?? "" },
                { "{{companyPhone}}", data.CompanyPhone ?? "" },
                { "{{companyAddress}}", data.CompanyAddress ?? "" },

                // Order info
                { "{{orderCode}}", data.OrderCode ?? "" },
                { "{{orderDate}}", data.OrderDate.ToString("dd/MM/yyyy HH:mm") },
                { "{{orderDateShort}}", data.OrderDate.ToString("dd/MM/yyyy") },
                { "{{orderTime}}", data.OrderDate.ToString("HH:mm") },

                // Partner info
                { "{{partnerName}}", data.PartnerName ?? "" },
                { "{{partnerDisplayName}}", data.PartnerDisplayName ?? data.PartnerName ?? "" },
                { "{{partnerPhone}}", data.PartnerPhone ?? "" },
                { "{{partnerAddress}}", data.PartnerAddress ?? "" },

                // Amounts
                { "{{totalAmount}}", FormatCurrency(data.TotalAmount) },
                { "{{totalAmountNumber}}", data.TotalAmount.ToString("N0") },
                { "{{paidAmount}}", FormatCurrency(data.PaidAmount) },
                { "{{paidAmountNumber}}", data.PaidAmount.ToString("N0") },
                { "{{remainingAmount}}", FormatCurrency(data.RemainingAmount) },
                { "{{remainingAmountNumber}}", data.RemainingAmount.ToString("N0") },

                // Status
                { "{{status}}", data.Status ?? "" },
                { "{{paymentStatus}}", data.PaymentStatus ?? "" },
                { "{{notes}}", data.Notes ?? "" },

                // Print type
                { "{{printType}}", data.PrintType == "Receive" ? "NHẬN ĐỒ" : "GIAO ĐỒ" },
                { "{{printTypeLower}}", data.PrintType == "Receive" ? "nhận" : "giao" },
            };

            // Replace placeholders
            var result = htmlTemplate;
            foreach (var placeholder in placeholders)
            {
                result = result.Replace(placeholder.Key, placeholder.Value);
            }

            // Render items table
            result = RenderItemsTable(result, data.Items);

            // Inject CSS
            if (!string.IsNullOrEmpty(cssStyles))
            {
                result = result.Replace("</head>", $"<style>{cssStyles}</style></head>");
                if (!result.Contains("</head>"))
                {
                    result = $"<style>{cssStyles}</style>{result}";
                }
            }

            return result;
        }

        private string RenderItemsTable(string template, List<OrderItemPrintDto> items)
        {
            // Tìm và thay thế {{itemsTable}}
            if (!template.Contains("{{itemsTable}}"))
            {
                return template;
            }

            var itemsHtml = new StringBuilder();
            itemsHtml.AppendLine("<table class='items-table' style='width: 100%; border-collapse: collapse;'>");
            itemsHtml.AppendLine("<thead>");
            itemsHtml.AppendLine("<tr>");
            itemsHtml.AppendLine("<th style='border: 1px solid #ccc; padding: 8px; text-align: left;'>STT</th>");
            itemsHtml.AppendLine("<th style='border: 1px solid #ccc; padding: 8px; text-align: left;'>Dịch vụ</th>");
            itemsHtml.AppendLine("<th style='border: 1px solid #ccc; padding: 8px; text-align: right;'>Số lượng</th>");
            itemsHtml.AppendLine("<th style='border: 1px solid #ccc; padding: 8px; text-align: right;'>Đơn giá</th>");
            itemsHtml.AppendLine("<th style='border: 1px solid #ccc; padding: 8px; text-align: right;'>Thành tiền</th>");
            itemsHtml.AppendLine("</tr>");
            itemsHtml.AppendLine("</thead>");
            itemsHtml.AppendLine("<tbody>");

            foreach (var (item, index) in items.Select((item, index) => (item, index)))
            {
                itemsHtml.AppendLine("<tr>");
                itemsHtml.AppendLine($"<td style='border: 1px solid #ccc; padding: 8px; text-align: center;'>{index + 1}</td>");
                itemsHtml.AppendLine($"<td style='border: 1px solid #ccc; padding: 8px;'>{item.ServiceName}</td>");
                itemsHtml.AppendLine($"<td style='border: 1px solid #ccc; padding: 8px; text-align: right;'>{item.Quantity} {item.UnitOfMeasure}</td>");
                itemsHtml.AppendLine($"<td style='border: 1px solid #ccc; padding: 8px; text-align: right;'>{FormatCurrency(item.UnitPrice)}</td>");
                itemsHtml.AppendLine($"<td style='border: 1px solid #ccc; padding: 8px; text-align: right; font-weight: bold;'>{FormatCurrency(item.TotalPrice)}</td>");
                itemsHtml.AppendLine("</tr>");
            }

            itemsHtml.AppendLine("</tbody>");
            itemsHtml.AppendLine("</table>");

            return template.Replace("{{itemsTable}}", itemsHtml.ToString());
        }

        private string FormatCurrency(decimal amount)
        {
            return new System.Globalization.CultureInfo("vi-VN").NumberFormat.CurrencySymbol + amount.ToString("N0");
        }
    }
}
