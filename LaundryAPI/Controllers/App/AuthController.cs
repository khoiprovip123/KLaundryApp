using Application.Auth.Commands;
using Application.Auth.Queries;
using LaundryAPI.Attributes;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LaundryAPI.Controllers.App;

[Route("api/app/auth")]
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController : BaseApiController
{
    [Uow]
    [HttpPost("login")]
    public async Task<IActionResult> AppLogin([FromBody] LoginCommand command)
    {
        var result = await Mediator.Send(command);

        // Login failure: throw → 400 qua GlobalExceptionFilter.
        if (result.Response == null)
            throw new UserFriendlyException(result.ErrorMessage ?? "Đăng nhập thất bại.");

        return Ok(result.Response);
    }

    /// <summary>
    /// Thông tin phiên đăng nhập (user + quyền) — FE gọi lúc F5/reload để menu
    /// phản ánh quyền mới mà không cần đăng nhập lại.
    /// </summary>
    [HttpGet("session-info")]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    [DisableRateLimiting]
    public async Task<IActionResult> SessionInfo()
    {
        var session = await Mediator.Send(new GetSessionInfoQuery());
        return Ok(session);
    }

    [Uow]
    [HttpPost("refresh")]
    public async Task<IActionResult> AppRefresh([FromBody] RefreshTokenCommand command)
    {
        var result = await Mediator.Send(command);

        // Refresh failure: throw → 401 qua GlobalExceptionFilter (FE interceptor đọc 401 để logout).
        if (result.Response == null)
            throw new UnauthorizedAccessException(result.ErrorMessage ?? "Phiên đăng nhập không hợp lệ.");

        return Ok(result.Response);
    }
}
