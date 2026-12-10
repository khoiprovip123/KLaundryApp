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
// Class-level Authorize; login/refresh ghi đè bằng AllowAnonymous (AllowAnonymous luôn thắng,
// ngược lại action-level Authorize sẽ bị class-level AllowAnonymous đè — cảnh báo ASP0026).
[Authorize(AuthenticationSchemes = "AppScheme")]
[EnableRateLimiting("auth")]
public class AuthController : BaseApiController
{
    [AllowAnonymous]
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
    [DisableRateLimiting]
    public async Task<IActionResult> SessionInfo()
    {
        var session = await Mediator.Send(new GetSessionInfoQuery());
        return Ok(session);
    }

    /// <summary>
    /// Đổi mật khẩu của user đang đăng nhập (AppScheme).
    /// </summary>
    [Uow]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand command)
    {
        await Mediator.Send(command);
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    [AllowAnonymous]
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
