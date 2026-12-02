using Domain.Entity;

namespace Application.Common.Abstractions;

/// <summary>
/// Cấp JWT cho luồng Admin/App. Implementation (sign key/issuer từ IConfiguration) ở Infrastructure.
/// </summary>
public interface IJwtService
{
    string GenerateAdminToken(ApplicationUser user, List<string> permissions);
    string GenerateAppToken(ApplicationUser user, string companyId, string companyName, List<string> permissions);
    string GenerateRefreshToken();
}
