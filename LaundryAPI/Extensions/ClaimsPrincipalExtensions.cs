using System.Security.Claims;

namespace LaundryAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string? GetCompanyId(this ClaimsPrincipal principal)
    {
        return principal.FindFirst("companyId")?.Value;
    }

    public static string? GetTokenType(this ClaimsPrincipal principal)
    {
        return principal.FindFirst("tokenType")?.Value;
    }

    public static string? GetUserId(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public static string? GetUserName(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Name)?.Value;
    }

    public static string? GetEmail(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Email)?.Value;
    }

    public static IEnumerable<string> GetPermissions(this ClaimsPrincipal principal)
    {
        return principal.FindAll("permission").Select(c => c.Value);
    }

    public static Guid? GetCompanyIdAsGuid(this ClaimsPrincipal principal)
    {
        var companyId = principal.GetCompanyId();
        if (Guid.TryParse(companyId, out var guid))
        {
            return guid;
        }
        return null;
    }
}
