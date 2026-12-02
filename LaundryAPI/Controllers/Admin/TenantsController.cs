using Infrastucture.MultiTenancy;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.Admin
{
    /// <summary>
    /// Quản lý Tenant (Platform-level API).
    /// Chỉ nên được gọi từ internal hoặc SuperAdmin.
    /// </summary>
    [ApiController]
    [Authorize(AuthenticationSchemes = "AdminScheme")]
    [Route("api/admin/[controller]")]
    public class TenantsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public TenantsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Tạo tenant mới: tạo database riêng, migrate schema và seed dữ liệu cơ bản.
        /// POST /api/admin/tenants
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateTenant(
            [FromBody] CreateTenantRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateTenantCommand(
                Identifier: request.Identifier,
                Name: request.Name,
                Hostname: request.Hostname,
                AdminEmail: request.AdminEmail,
                AdminPassword: request.AdminPassword
            );

            var result = await _mediator.Send(command, cancellationToken);

            return result.Success
                ? Ok(new { tenantId = result.TenantId, message = result.Message })
                : BadRequest(new { message = result.Message });
        }
    }

    public record CreateTenantRequest(
        /// <summary>Định danh ngắn gọn, dùng làm subdomain. VD: "nhakhoa"</summary>
        string Identifier,
        /// <summary>Tên hiển thị đầy đủ. VD: "Nha Khoa ABC"</summary>
        string Name,
        /// <summary>Hostname định tuyến. VD: "nhakhoa.domain.com"</summary>
        string Hostname,
        string AdminEmail,
        string AdminPassword
    );
}
