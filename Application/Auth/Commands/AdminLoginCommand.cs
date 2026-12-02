using Application.Auth.Models;
using Application.Common.Abstractions;
using DomainRoles = Domain.Constants.Roles;
using Domain.Entity;
using Domain.Service;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Auth.Commands;

public class AdminLoginCommand : IRequest<AdminAuthResult>
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AdminRefreshTokenCommand : IRequest<AdminAuthResult>
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class AdminLoginCommandHandler : IRequestHandler<AdminLoginCommand, AdminAuthResult>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IPermissionGroupService _permissionGroupService;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;

    public AdminLoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IPermissionGroupService permissionGroupService,
        IJwtService jwtService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _permissionGroupService = permissionGroupService;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<AdminAuthResult> Handle(AdminLoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
            return Fail("Invalid credentials");

        // lockoutOnFailure: true → khóa account sau N lần sai liên tiếp (chống brute-force)
        var signIn = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signIn.Succeeded)
            return Fail("Invalid credentials");

        var isAdmin = await _userManager.IsInRoleAsync(user, DomainRoles.SuperAdmin);
        if (!isAdmin)
            return Fail("Access denied: SuperAdmin only");

        if (!user.Active)
            return Fail("Access denied: Account is inactive");

        return new AdminAuthResult { Response = await BuildResponseAsync(user) };
    }

    private async Task<AdminLoginResponse> BuildResponseAsync(ApplicationUser user, string? refreshToken = null)
    {
        // SuperAdmin có tất cả permissions (khớp PermissionGroupService.HasAccess)
        var permissions = user.IsSuperAdmin
            ? DomainRoles.Permissions.SuperAdminPermissions.ToList()
            : await _permissionGroupService.GetUserPermissionsAsync(user.Id);

        var token = _jwtService.GenerateAdminToken(user, permissions);
        refreshToken ??= await _refreshTokenService.IssueAsync(user.Id, "admin", null);

        return new AdminLoginResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            TokenType = "admin",
            User = new AdminLoginUserInfo
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = DomainRoles.SuperAdmin,
                IsSuperAdmin = true,
                Permissions = permissions
            }
        };
    }

    private static AdminAuthResult Fail(string message) => new() { ErrorMessage = message };
}

public class AdminRefreshTokenCommandHandler : IRequestHandler<AdminRefreshTokenCommand, AdminAuthResult>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPermissionGroupService _permissionGroupService;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;

    public AdminRefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        IPermissionGroupService permissionGroupService,
        IJwtService jwtService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _permissionGroupService = permissionGroupService;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<AdminAuthResult> Handle(AdminRefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var rotated = await _refreshTokenService.RotateAsync(request.RefreshToken, "admin");
        if (rotated == null)
            return Fail("Invalid refresh token");

        var user = await _userManager.FindByIdAsync(rotated.Value.UserId);
        if (user == null || !user.Active)
            return Fail("Invalid refresh token");

        var isAdmin = await _userManager.IsInRoleAsync(user, DomainRoles.SuperAdmin);
        if (!isAdmin)
            return Fail("Access denied: SuperAdmin only");

        // Luồng refresh admin: SuperAdmin luôn active-check pass ở trên; permissions như login.
        return new AdminAuthResult { Response = await BuildAdminResponseAsync(user, rotated.Value.NewRefreshToken) };
    }

    private async Task<AdminLoginResponse> BuildAdminResponseAsync(ApplicationUser user, string refreshToken)
    {
        var permissions = user.IsSuperAdmin
            ? DomainRoles.Permissions.SuperAdminPermissions.ToList()
            : await _permissionGroupService.GetUserPermissionsAsync(user.Id);

        return new AdminLoginResponse
        {
            Token = _jwtService.GenerateAdminToken(user, permissions),
            RefreshToken = refreshToken,
            TokenType = "admin",
            User = new AdminLoginUserInfo
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = DomainRoles.SuperAdmin,
                IsSuperAdmin = true,
                Permissions = permissions
            }
        };
    }

    private static AdminAuthResult Fail(string message) => new() { ErrorMessage = message, Unauthorized = true };
}
