using Application.Auth.Commands;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Domain.Entity;

namespace LaundryAPI.Controllers.App;

[Route("api/app/auth")]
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
    public async Task<IActionResult> AppLogin([FromBody] LoginCommand command)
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

        // 2. Get user's CompanyId
        var userId = Guid.TryParse(user.Id, out var guid) ? guid : Guid.Empty;
        var companyId = await GetUserCompanyId(userId);
        if (string.IsNullOrEmpty(companyId))
        {
            return BadRequest(new { message = "Access denied: No company assigned" });
        }

        // 3. Check user is NOT SuperAdmin
        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (isSuperAdmin)
        {
            return BadRequest(new { message = "Access denied: Please use Admin login" });
        }

        // 4. Get company name and permissions
        var companyName = await GetCompanyName(companyId);
        var permissions = await GetUserPermissions(userId);

        // 5. Generate App JWT with CompanyId
        var token = _jwtService.GenerateAppToken(user, companyId, companyName, permissions);

        return Ok(new
        {
            token,
            tokenType = "app",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                companyId,
                companyName,
                role = await GetUserRole(userId),
                permissions
            }
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AppRefresh([FromBody] RefreshTokenCommand command)
    {
        // Validate refresh token with TokenType = "app"
        // TODO: Implement refresh token validation
        return BadRequest(new { message = "Refresh token not implemented yet" });
    }

    private async Task<string?> GetUserCompanyId(Guid userId)
    {
        // TODO: Get CompanyId from database
        // For now, return null
        return null;
    }

    private async Task<string> GetUserRole(Guid userId)
    {
        // TODO: Get user role from database
        return "CompanyAdmin";
    }

    private async Task<string?> GetCompanyName(string companyId)
    {
        // TODO: Get company name from database
        return "Default Company";
    }

    private async Task<List<string>> GetUserPermissions(Guid userId)
    {
        // TODO: Get permissions from database
        return new List<string>();
    }
}
