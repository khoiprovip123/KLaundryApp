using Application.Auth.Commands;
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
    [HttpPost("login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginCommand command)
    {
        var result = await Mediator.Send(command);

        // Login failure: 400 như behavior cũ.
        if (result.Response == null)
            return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AdminRefresh([FromBody] AdminRefreshTokenCommand command)
    {
        var result = await Mediator.Send(command);

        // Refresh failure: 401 như behavior cũ.
        if (result.Response == null)
            return Unauthorized(new { message = result.ErrorMessage });

        return Ok(result.Response);
    }
}
