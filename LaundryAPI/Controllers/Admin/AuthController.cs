using Application.Auth.Commands;
using LaundryAPI.Attributes;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/auth")]
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController : BaseApiController
{
    [Uow]
    [HttpPost("login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginCommand command)
    {
        var result = await Mediator.Send(command);

        // Login failure: throw → 400 qua GlobalExceptionFilter.
        if (result.Response == null)
            throw new UserFriendlyException(result.ErrorMessage ?? "Đăng nhập thất bại.");

        return Ok(result.Response);
    }

    [Uow]
    [HttpPost("refresh")]
    public async Task<IActionResult> AdminRefresh([FromBody] AdminRefreshTokenCommand command)
    {
        var result = await Mediator.Send(command);

        // Refresh failure: throw → 401 qua GlobalExceptionFilter.
        if (result.Response == null)
            throw new UnauthorizedAccessException(result.ErrorMessage ?? "Phiên đăng nhập không hợp lệ.");

        return Ok(result.Response);
    }
}
