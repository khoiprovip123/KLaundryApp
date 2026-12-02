using Application.Auth.Commands;
using Domain.Constants;
using Domain.Entity;
using Domain.Service;
using Infrastucture.Data;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace LaundryAPI.Controllers.App;

[Route("api/app/auth")]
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
    private readonly LaundryDbContext _db;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtService jwtService,
        IPermissionGroupService permissionGroupService,
        IRefreshTokenService refreshTokenService,
        LaundryDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _permissionGroupService = permissionGroupService;
        _refreshTokenService = refreshTokenService;
        _db = db;
    }

    [HttpPost("login")]
    public async Task<IActionResult> AppLogin([FromBody] LoginCommand command)
    {
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null)
            return BadRequest(new { message = "Invalid credentials" });

        // lockoutOnFailure: true → khóa account sau N lần sai liên tiếp (chống brute-force)
        var signIn = await _signInManager.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true);
        if (!signIn.Succeeded)
            return BadRequest(new { message = "Invalid credentials" });

        var (ok, error) = await ValidateAppUserAsync(user);
        if (!ok)
            return BadRequest(new { message = error });

        return await BuildLoginResponseAsync(user);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AppRefresh([FromBody] RefreshTokenCommand command)
    {
        var rotated = await _refreshTokenService.RotateAsync(command.RefreshToken, "app");
        if (rotated == null)
            return Unauthorized(new { message = "Invalid refresh token" });

        var user = await _userManager.FindByIdAsync(rotated.Value.UserId);
        if (user == null || !user.Active)
            return Unauthorized(new { message = "Invalid refresh token" });

        var (ok, error) = await ValidateAppUserAsync(user);
        if (!ok)
            return Unauthorized(new { message = error });

        return await BuildLoginResponseAsync(user, rotated.Value.NewRefreshToken);
    }

    private async Task<(bool Ok, string Error)> ValidateAppUserAsync(ApplicationUser user)
    {
        if (await _userManager.IsInRoleAsync(user, Roles.SuperAdmin))
            return (false, "Access denied: Please use Admin login");
        if (!user.Active)
            return (false, "Access denied: Account is inactive");
        if (user.CompanyId == null)
            return (false, "Access denied: No company assigned");

        var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == user.CompanyId.Value);
        if (company == null)
            return (false, "Access denied: Company not found");
        if (!company.Active)
            return (false, "Access denied: Company is inactive");
        if (company.PeriodLockDate.HasValue && company.PeriodLockDate.Value < DateTime.UtcNow)
            return (false, "Access denied: Subscription expired");

        return (true, string.Empty);
    }

    private async Task<IActionResult> BuildLoginResponseAsync(ApplicationUser user, string? refreshToken = null)
    {
        var companyId = user.CompanyId!.Value.ToString();
        var companyName = await _db.Companies
            .Where(c => c.Id == user.CompanyId.Value)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync() ?? string.Empty;
        var permissions = await ResolvePermissionsAsync(user);

        var token = _jwtService.GenerateAppToken(user, companyId, companyName, permissions);
        refreshToken ??= await _refreshTokenService.IssueAsync(user.Id, "app", user.CompanyId.Value);

        return Ok(new
        {
            token,
            refreshToken,
            tokenType = "app",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                companyId,
                companyName,
                role = user.IsUserRoot ? Roles.UserRoot : Roles.Employee,
                isSuperAdmin = false,
                permissions
            }
        });
    }

    private async Task<List<string>> ResolvePermissionsAsync(ApplicationUser user)
    {
        // Khớp semantics của PermissionGroupService.HasAccess: UserRoot/SuperAdmin có toàn quyền
        if (user.IsSuperAdmin || user.IsUserRoot)
            return Roles.Permissions.UserRootPermissions.ToList();

        return await _permissionGroupService.GetUserPermissionsAsync(user.Id);
    }
}
