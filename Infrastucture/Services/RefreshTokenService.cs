using Application.Common.Abstractions;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Services;

/// <summary>
/// Refresh token (EF). Chuyển từ LaundryAPI/Services sang Infrastructure — logic giữ nguyên,
/// interface khai báo ở Application.Common.Abstractions để handler Auth dùng được.
/// </summary>
public class RefreshTokenService : IRefreshTokenService
{
    // ponytail: 14 ngày cố định — nếu cần config thì thêm Jwt:RefreshTokenDays
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    private readonly LaundryDbContext _db;
    private readonly IJwtService _jwtService;

    public RefreshTokenService(LaundryDbContext db, IJwtService jwtService)
    {
        _db = db;
        _jwtService = jwtService;
    }

    public async Task<string> IssueAsync(string userId, string tokenType, Guid? companyId)
    {
        var token = new RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            TokenType = tokenType,
            UserId = userId,
            CompanyId = companyId,
            ExpiresAt = DateTime.UtcNow.Add(Lifetime)
        };

        _db.RefreshTokens.Add(token);
        await _db.SaveChangesAsync();
        return token.Token;
    }

    public async Task<(string UserId, string NewRefreshToken)?> RotateAsync(string refreshToken, string tokenType)
    {
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == refreshToken && t.TokenType == tokenType);

        if (stored == null || !stored.IsActive)
            return null;

        // Rotate: revoke token cũ, cấp token mới
        stored.RevokedAt = DateTime.UtcNow;
        var newToken = new RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            TokenType = tokenType,
            UserId = stored.UserId,
            CompanyId = stored.CompanyId,
            ExpiresAt = DateTime.UtcNow.Add(Lifetime)
        };

        _db.RefreshTokens.Add(newToken);
        await _db.SaveChangesAsync();
        return (stored.UserId, newToken.Token);
    }
}
