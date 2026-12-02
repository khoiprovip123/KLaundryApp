using Domain.Interfaces;
using LHK.Share.Users;
using System;

namespace Domain.Service;

/// <summary>
/// Nguồn tenant duy nhất cho query filter + write guard của LaundryDbContext.
/// Mặc định lấy CompanyId từ claim của request; override chỉ qua ITenantScope.Begin
/// sau khi đã authorize ở Application (cross-tenant có chủ đích, không tự động theo SuperAdmin).
/// </summary>
public class TenantContext : ITenantContext, ITenantScope
{
    private readonly ICurrentUser _currentUser;
    private Guid? _explicitCompanyId;

    public TenantContext(ICurrentUser currentUser)
        => _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));

    public Guid? CompanyId => _explicitCompanyId ?? _currentUser.CompanyId;

    /// <summary>
    /// Chỉ SuperAdmin được chuyển sang company khác; user thường chỉ "mở" scope của chính mình
    /// (no-op, giữ nguyên hành vi). Background job/anonymous không mở được scope — fail-closed.
    /// </summary>
    public IDisposable Begin(Guid companyId)
    {
        if (!_currentUser.IsSuperAdmin && _currentUser.CompanyId != companyId)
            throw new UnauthorizedAccessException(
                "Không có quyền mở tenant scope cho cửa hàng khác.");

        var previous = _explicitCompanyId;
        _explicitCompanyId = companyId;
        return new Scope(this, previous);
    }

    private sealed class Scope : IDisposable
    {
        private readonly TenantContext _owner;
        private readonly Guid? _previous;
        private bool _disposed;

        public Scope(TenantContext owner, Guid? previous)
        {
            _owner = owner;
            _previous = previous;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _owner._explicitCompanyId = _previous;
            _disposed = true;
        }
    }
}
