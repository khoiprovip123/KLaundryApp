using Application.Auth.Commands;
using Application.Auth.Models;
using Application.Common.Abstractions;
using Domain.Interfaces;
using DomainRoles = Domain.Constants.Roles;
using Domain.Entity;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Auth.Queries;

/// <summary>
/// Thông tin phiên đăng nhập hiện tại (user + quyền + thông tin cơ bản) — FE gọi lúc F5/reload
/// để đồng bộ menu theo quyền mới mà không cần đăng nhập lại.
/// </summary>
public class GetSessionInfoQuery : IRequest<AppSessionInfo>
{
    public class GetSessionInfoQueryHandler : IRequestHandler<GetSessionInfoQuery, AppSessionInfo>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICompanyService _companyService;
        private readonly IPermissionGroupService _permissionGroupService;
        private readonly IWorkContext _workContext;

        public GetSessionInfoQueryHandler(
            UserManager<ApplicationUser> userManager,
            ICompanyService companyService,
            IPermissionGroupService permissionGroupService,
            IWorkContext workContext)
        {
            _userManager = userManager;
            _companyService = companyService;
            _permissionGroupService = permissionGroupService;
            _workContext = workContext;
        }

        public async Task<AppSessionInfo> Handle(GetSessionInfoQuery request, CancellationToken cancellationToken)
        {
            var userId = _workContext.UserId;
            if (string.IsNullOrEmpty(userId))
                throw new UserFriendlyException("Không xác định được người dùng", "UNAUTHORIZED");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || !user.Active)
                throw new UserFriendlyException("Tài khoản không hợp lệ", "UNAUTHORIZED");

            // Re-validate như login (cửa hàng còn hoạt động, subscription còn hạn).
            var (ok, error) = await AppLoginSupport.ValidateAppUserAsync(_userManager, _companyService, user);
            if (!ok)
                throw new UserFriendlyException(error, "UNAUTHORIZED");

            var company = user.CompanyId.HasValue ? await _companyService.GetByIdAsync(user.CompanyId.Value) : null;
            var permissions = await AppLoginSupport.ResolvePermissionsAsync(_permissionGroupService, user);

            return new AppSessionInfo
            {
                User = new AppLoginUserInfo
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    CompanyId = user.CompanyId?.ToString() ?? string.Empty,
                    CompanyName = company?.CompanyName ?? string.Empty,
                    Role = user.IsUserRoot ? DomainRoles.UserRoot : DomainRoles.Employee,
                    IsSuperAdmin = false,
                    Permissions = permissions
                },
                Permissions = permissions
            };
        }
    }
}

public class AppSessionInfo
{
    public AppLoginUserInfo User { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
}
