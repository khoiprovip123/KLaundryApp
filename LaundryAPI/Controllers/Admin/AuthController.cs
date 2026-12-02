using Application.Auth.Commands;
using Domain.Constants;
using Domain.Entity;
using Domain.Service;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/auth")]
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtService _jwtService;
    private readonly IPermissionGroupService _permissionGroupService;
    private readonly IRefreshTokenService _refreshTokenService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtService jwtService,
        IPermissionGroupService permissionGroupService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _permissionGroupService = permissionGroupService;
        _refreshTokenService = refreshTokenService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> AdminLogin([FromBody] LoginCommand command)
    {
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null)
            return BadRequest(new { message = "Invalid credentials" });

        // lockoutOnFailure: true → khóa account sau N lần sai liên tiếp (chống brute-force)
        var signIn = await _signInManager.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true);
        if (!signIn.Succeeded)
            return BadRequest(new { message = "Invalid credentials" });

        var isAdmin = await _userManager.IsInRoleAsync(user, Roles.SuperAdmin);
        if (!isAdmin)
            return BadRequest(new { message = "Access denied: SuperAdmin only" });

        if (!user.Active)
            return BadRequest(new { message = "Access denied: Account is inactive" });

        return await BuildLoginResponseAsync(user);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AdminRefresh([FromBody] RefreshTokenCommand command)
    {
        var rotated = await _refreshTokenService.RotateAsync(command.RefreshToken, "admin");
        if (rotated == null)
            return Unauthorized(new { message = "Invalid refresh token" });

        var user = await _userManager.FindByIdAsync(rotated.Value.UserId);
        if (user == null || !user.Active)
            return Unauthorized(new { message = "Invalid refresh token" });

        var isAdmin = await _userManager.IsInRoleAsync(user, Roles.SuperAdmin);
        if (!isAdmin)
            return Unauthorized(new { message = "Access denied: SuperAdmin only" });

        return await BuildLoginResponseAsync(user, rotated.Value.NewRefreshToken);
    }

    private async Task<IActionResult> BuildLoginResponseAsync(ApplicationUser user, string? refreshToken = null)
    {
        // SuperAdmin có tất cả permissions (khớp PermissionGroupService.HasAccess)
        var permissions = user.IsSuperAdmin
            ? Roles.Permissions.SuperAdminPermissions.ToList()
            : await _permissionGroupService.GetUserPermissionsAsync(user.Id);

        var token = _jwtService.GenerateAdminToken(user, permissions);
        refreshToken ??= await _refreshTokenService.IssueAsync(user.Id, "admin", null);

        return Ok(new
        {
            token,
            refreshToken,
            tokenType = "admin",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                role = Roles.SuperAdmin,
                isSuperAdmin = true,
                permissions
            }
        });
    }
}
