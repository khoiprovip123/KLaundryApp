using System.Collections.Generic;
using Application.DTOs;

namespace Application.Common.Abstractions
{
    /// <summary>
    /// Export Excel (EPPlus) — dựng worksheet nằm ở Infrastructure, Application/API chỉ gọi.
    /// </summary>
    public interface IExcelExportService
    {
        byte[] ExportOrdersToExcel(IEnumerable<OrderDto> orders);

        byte[] ExportRevenueReportToExcel(RevenueReportDto report);
    }
}
