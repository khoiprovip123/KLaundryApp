using Application.Auth.Models;
using Application.Common.Abstractions;
using DomainRoles = Domain.Constants.Roles;
using Domain.Entity;
using Domain.Service;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Auth.Commands;

public class LoginCommand : IRequest<AppAuthResult>
{
    /// <summary>Email hoặc số điện thoại của người dùng cửa hàng.</summary>
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenCommand : IRequest<AppAuthResult>
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, AppAuthResult>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ICompanyService _companyService;
    private readonly IPermissionGroupService _permissionGroupService;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;

    public LoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ICompanyService companyService,
        IPermissionGroupService permissionGroupService,
        IJwtService jwtService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _companyService = companyService;
        _permissionGroupService = permissionGroupService;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<AppAuthResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var identifier = request.Email.Trim();
        // Đăng nhập bằng email hoặc số điện thoại (thử email trước, fallback phone).
        // ponytail: exact match trên PhoneNumber — nếu sau này cần chuẩn hoá SĐT (lược khoảng cách/dấu) thì thêm ở đây.
        var user = await _userManager.FindByEmailAsync(identifier);
        if (user == null && !identifier.Contains('@'))
            // ponytail: sync query vì Application không tham chiếu EF; nếu cần async thì đưa lookup qua I*Service ở Domain.Service.
            user = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == identifier);
        if (user == null)
            return Fail("Invalid credentials");

        // lockoutOnFailure: true → khóa account sau N lần sai liên tiếp (chống brute-force)
        var signIn = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signIn.Succeeded)
            return Fail("Invalid credentials");

        var (ok, error) = await AppLoginSupport.ValidateAppUserAsync(_userManager, _companyService, user);
        if (!ok)
            return Fail(error);

        return new AppAuthResult
        {
            Response = await AppLoginSupport.BuildLoginResponseAsync(
                _jwtService, _refreshTokenService, _companyService, _permissionGroupService, user)
        };
    }

    private static AppAuthResult Fail(string message) => new() { ErrorMessage = message };
}

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AppAuthResult>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICompanyService _companyService;
    private readonly IPermissionGroupService _permissionGroupService;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;

    public RefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        ICompanyService companyService,
        IPermissionGroupService permissionGroupService,
        IJwtService jwtService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _companyService = companyService;
        _permissionGroupService = permissionGroupService;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<AppAuthResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var rotated = await _refreshTokenService.RotateAsync(request.RefreshToken, "app");
        if (rotated == null)
            return Fail("Invalid refresh token");

        var user = await _userManager.FindByIdAsync(rotated.Value.UserId);
        if (user == null || !user.Active)
            return Fail("Invalid refresh token");

        var (ok, error) = await AppLoginSupport.ValidateAppUserAsync(_userManager, _companyService, user);
        if (!ok)
            return Fail(error);

        return new AppAuthResult
        {
            Response = await AppLoginSupport.BuildLoginResponseAsync(
                _jwtService, _refreshTokenService, _companyService, _permissionGroupService, user,
                rotated.Value.NewRefreshToken)
        };
    }

    // Luồng refresh cũ trả 401 cho mọi lỗi → Unauthorized: true.
    private static AppAuthResult Fail(string message) => new() { ErrorMessage = message, Unauthorized = true };
}

/// <summary>Logic dùng chung cho login/refresh app — khớp behavior cũ của AuthController.</summary>
internal static class AppLoginSupport
{
    public static async Task<(bool Ok, string Error)> ValidateAppUserAsync(
        UserManager<ApplicationUser> userManager,
        ICompanyService companyService,
        ApplicationUser user)
    {
        if (await userManager.IsInRoleAsync(user, DomainRoles.SuperAdmin))
            return (false, "Access denied: Please use Admin login");
        if (!user.Active)
            return (false, "Access denied: Account is inactive");
        if (user.CompanyId == null)
            return (false, "Access denied: No company assigned");

        var company = await companyService.GetByIdAsync(user.CompanyId.Value);
        if (company == null)
            return (false, "Access denied: Company not found");
        if (!company.Active)
            return (false, "Access denied: Company is inactive");
        if (company.PeriodLockDate.HasValue && company.PeriodLockDate.Value < DateTime.UtcNow)
            return (false, "Access denied: Subscription expired");

        return (true, string.Empty);
    }

    public static async Task<AppLoginResponse> BuildLoginResponseAsync(
        IJwtService jwtService,
        IRefreshTokenService refreshTokenService,
        ICompanyService companyService,
        IPermissionGroupService permissionGroupService,
        ApplicationUser user,
        string? refreshToken = null)
    {
        var companyId = user.CompanyId!.Value.ToString();
        var company = await companyService.GetByIdAsync(user.CompanyId.Value);
        var companyName = company?.CompanyName ?? string.Empty;
        var permissions = await ResolvePermissionsAsync(permissionGroupService, user);

        var token = jwtService.GenerateAppToken(user, companyId, companyName, permissions);
        refreshToken ??= await refreshTokenService.IssueAsync(user.Id, "app", user.CompanyId.Value);

        return new AppLoginResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            TokenType = "app",
            User = new AppLoginUserInfo
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                CompanyId = companyId,
                CompanyName = companyName,
                Role = user.IsUserRoot ? DomainRoles.UserRoot : DomainRoles.Employee,
                IsSuperAdmin = false,
                Permissions = permissions
            }
        };
    }

    // Khớp semantics của PermissionGroupService.HasAccess: UserRoot/SuperAdmin có toàn quyền.
    // internal để GetMyPermissionsQuery (sync menu theo quyền mới) dùng chung.
    internal static async Task<List<string>> ResolvePermissionsAsync(
        IPermissionGroupService permissionGroupService, ApplicationUser user)
    {
        if (user.IsSuperAdmin || user.IsUserRoot)
            return DomainRoles.Permissions.UserRootPermissions.ToList();

        return await permissionGroupService.GetUserPermissionsAsync(user.Id);
    }
}
