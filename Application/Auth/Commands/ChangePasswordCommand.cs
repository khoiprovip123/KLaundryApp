using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Auth.Commands;

public class ChangePasswordCommand : IRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWorkContext _workContext;

    public ChangePasswordCommandHandler(UserManager<ApplicationUser> userManager, IWorkContext workContext)
    {
        _userManager = userManager;
        _workContext = workContext;
    }

    public async Task Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = _workContext.UserId;
        if (string.IsNullOrEmpty(userId))
            throw new UserFriendlyException("Không xác định được người dùng", "UNAUTHORIZED");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !user.Active)
            throw new UserFriendlyException("Tài khoản không hợp lệ", "UNAUTHORIZED");

        // Identity tự validate: mật khẩu hiện tại đúng + mật khẩu mới đạt policy (độ dài, chữ hoa/số...).
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)), "CHANGE_PASSWORD_FAILED");
    }
}
