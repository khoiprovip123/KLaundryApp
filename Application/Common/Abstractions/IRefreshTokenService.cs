namespace Application.Common.Abstractions;

/// <summary>
/// Refresh token: cấp mới + rotate (1 token dùng 1 lần). Implementation (EF) ở Infrastructure.
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>Cấp refresh token mới cho user.</summary>
    Task<string> IssueAsync(string userId, string tokenType, Guid? companyId);

    /// <summary>
    /// Validate + rotate refresh token (1 token chỉ dùng 1 lần).
    /// Trả null nếu token không tồn tại, sai loại, đã revoke hoặc hết hạn.
    /// </summary>
    Task<(string UserId, string NewRefreshToken)?> RotateAsync(string refreshToken, string tokenType);

    /// <summary>Thu hồi toàn bộ refresh token còn hiệu lực của mọi user thuộc company (huỷ session).</summary>
    Task RevokeAllForCompanyAsync(Guid companyId);
}
