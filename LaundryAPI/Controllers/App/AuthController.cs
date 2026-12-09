using Application.Auth.Commands;
using Application.Auth.Queries;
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
    [HttpPost("login")]
    public async Task<IActionResult> AppLogin([FromBody] LoginCommand command)
    {
        var result = await Mediator.Send(command);

        // Login failure: 400 như behavior cũ.
        if (result.Response == null)
            return BadRequest(new { message = result.ErrorMessage });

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

    [HttpPost("refresh")]
    public async Task<IActionResult> AppRefresh([FromBody] RefreshTokenCommand command)
    {
        var result = await Mediator.Send(command);

        // Refresh failure: 401 như behavior cũ.
        if (result.Response == null)
            return Unauthorized(new { message = result.ErrorMessage });

        return Ok(result.Response);
    }
}
