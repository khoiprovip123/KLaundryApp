using Application.ServiceCategories.Commands;
using Application.ServiceCategories.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

/// <summary>
/// CRUD Loại dịch vụ (Giặt/Sấy/Hấp ủi/…) — người dùng tự quản lý trong cửa hàng của mình.
/// Tái sử dụng quyền của dịch vụ: xem = Services_View, tạo/sửa/xoá = Services_*.
/// </summary>
[Route("api/app/service-categories")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class ServiceCategoriesController : BaseApiController
{
    [HttpGet]
    [CheckAccess(Actions = Permissions.Services_View)]
    public async Task<IActionResult> GetCategories([FromQuery] GetPageServiceCategoryQuery query)
    {
        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [Uow]
    [HttpPost]
    [CheckAccess(Actions = Permissions.Services_Create)]
    public async Task<IActionResult> Create([FromBody] CreateServiceCategoryCommand command)
    {
        var category = await Mediator.Send(command);
        return Ok(category);
    }

    [Uow]
    [HttpPut("{id}")]
    [CheckAccess(Actions = Permissions.Services_Update)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateServiceCategoryCommand command)
    {
        command.Id = id;
        await Mediator.Send(command);
        return Ok();
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Services_Delete)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteServiceCategoryCommand { Id = id });
        return Ok();
    }
}
