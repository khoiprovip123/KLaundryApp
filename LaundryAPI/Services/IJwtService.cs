using Domain.Entity;

namespace LaundryAPI.Services;

public interface IJwtService
{
    string GenerateAdminToken(ApplicationUser user, List<string> permissions);
    string GenerateAppToken(ApplicationUser user, string companyId, string companyName, List<string> permissions);
    string GenerateRefreshToken();
}
