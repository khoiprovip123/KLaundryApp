using Domain.Interfaces;
using LHK.Share.Users;
using System;

namespace Domain.Service;

/// <summary>
/// Implementation của IWorkContext — chỉ đọc context từ ICurrentUser (claim của request).
/// </summary>
public class WorkContext : IWorkContext
{
    private readonly ICurrentUser _currentUser;

    public WorkContext(ICurrentUser currentUser)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public ICurrentUser CurrentUser => _currentUser;

    public string? UserId => _currentUser.Id;

    public Guid? CompanyId => _currentUser.CompanyId;

    public bool IsSuperAdmin => _currentUser.IsSuperAdmin;

    public bool IsAuthenticated => _currentUser.IsAuthenticated;
}
