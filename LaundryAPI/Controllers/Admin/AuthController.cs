using Application.Auth.Commands;
using LaundryAPI.Attributes;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Domain.Entity;

namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/auth")]
[ApiController]
[AllowAnonymous]
public class AuthController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> AdminLogin([FromBody] LoginCommand command)
    {
        // 1. Validate credentials
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, command.Password);
        if (!passwordValid)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        // 2. Check if user is SuperAdmin
        var isAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (!isAdmin)
        {
            return BadRequest(new { message = "Access denied: SuperAdmin only" });
        }

        // 3. Get user permissions
        var userId = Guid.TryParse(user.Id, out var guid) ? guid : Guid.Empty;
        var permissions = await GetUserPermissions(userId);

        // 4. Generate Admin JWT
        var token = _jwtService.GenerateAdminToken(user, permissions);

        return Ok(new
        {
            token,
            tokenType = "admin",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                role = "SuperAdmin",
                permissions
            }
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AdminRefresh([FromBody] RefreshTokenCommand command)
    {
        // Validate refresh token with TokenType = "admin"
        // TODO: Implement refresh token validation
        return BadRequest(new { message = "Refresh token not implemented yet" });
    }

    private async Task<List<string>> GetUserPermissions(Guid userId)
    {
        // TODO: Get permissions from database
        // For now, return empty list
        return new List<string>();
    }
}
