using LHK.Share.Users;
using System;

namespace Domain.Interfaces;

/// <summary>
/// Truy cập user/company context của request hiện tại (đọc từ claim).
/// </summary>
public interface IWorkContext
{
    /// <summary>
    /// Lấy ICurrentUser để truy cập thông tin user hiện tại
    /// </summary>
    ICurrentUser CurrentUser { get; }

    /// <summary>
    /// Lấy UserId từ CurrentUser
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Lấy CompanyId từ CurrentUser
    /// </summary>
    Guid? CompanyId { get; }

    /// <summary>
    /// Kiểm tra user có phải SuperAdmin không
    /// </summary>
    bool IsSuperAdmin { get; }

    /// <summary>
    /// Kiểm tra user đã authenticated chưa
    /// </summary>
    bool IsAuthenticated { get; }
}
