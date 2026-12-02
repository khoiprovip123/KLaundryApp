using Application.Common.Abstractions;
using Application.Orders.Queries;
using Application.Reports.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class ExportController : BaseApiController
    {
        private readonly IExcelExportService _excelExportService;

        public ExportController(IExcelExportService excelExportService)
        {
            _excelExportService = excelExportService;
        }

        [HttpGet("orders/excel")]
        [CheckAccess(Actions = Permissions.Orders_View)]
        public async Task<IActionResult> ExportOrdersToExcel([FromQuery] GetOrdersQuery query)
        {
            // Lấy dữ liệu đơn hàng
            var ordersResult = await Mediator.Send(query);

            // Tạo Excel
            var bytes = _excelExportService.ExportOrdersToExcel(ordersResult.Items);

            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"DonHang_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx");
        }

        [HttpGet("revenue/excel")]
        [CheckAccess(Actions = Permissions.Orders_View)]
        public async Task<IActionResult> ExportRevenueToExcel([FromQuery] GetRevenueReportQuery query)
        {
            // Lấy dữ liệu báo cáo
            var report = await Mediator.Send(query);

            // Tạo Excel
            var bytes = _excelExportService.ExportRevenueReportToExcel(report);

            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx");
        }
    }
}
