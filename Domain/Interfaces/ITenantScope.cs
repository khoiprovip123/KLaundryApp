using System;

namespace Domain.Interfaces;

/// <summary>
/// Seam duy nhất để chạy thao tác ngoài tenant claim của user (provisioning, maintenance,
/// seeder) với tenant scope tường minh. DbContext KHÔNG tự cấp quyền cross-tenant:
/// chỉ code đã được authorize ở tầng Application mới được mở scope, và scope chỉ sống trong using.
/// Implementation chỉ cho SuperAdmin chuyển sang company khác; user thường chỉ mở được
/// scope của chính mình; background/anonymous bị từ chối (fail-closed).
/// </summary>
public interface ITenantScope
{
    /// <summary>
    /// Đặt CompanyId hiện tại thành <paramref name="companyId"/> cho tới khi dispose.
    /// Trả về previous scope khi dispose (hỗ trợ lồng nhau).
    /// </summary>
    IDisposable Begin(Guid companyId);
}
