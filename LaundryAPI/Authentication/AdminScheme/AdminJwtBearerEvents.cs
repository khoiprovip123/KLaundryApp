using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Security.Claims;
using LaundryAPI.Extensions;

namespace LaundryAPI.Authentication.AdminScheme;

public class AdminJwtBearerEvents : JwtBearerEvents
{
    public AdminJwtBearerEvents()
    {
        // Subscribe to the OnTokenValidated event
        OnTokenValidated = async (TokenValidatedContext context) =>
        {
            // Validate tokenType is "admin"
            var tokenType = context.Principal?.GetTokenType();
            if (tokenType != "admin")
            {
                context.Fail("Invalid token type for Admin scheme");
                return;
            }

            // Validate role is SuperAdmin
            var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "SuperAdmin")
            {
                context.Fail("Access denied: SuperAdmin only");
                return;
            }

            await Task.CompletedTask;
        };

        // Subscribe to the OnAuthenticationFailed event
        OnAuthenticationFailed = async (AuthenticationFailedContext context) =>
        {
            // Header HTTP chỉ nhận ASCII 1 dòng — message của IdentityModel có newline → Kestrel 500.
            context.Response.Headers.Append("Token-Error", ToHeaderSafe(context.Exception.Message));

            if (context.Exception is SecurityTokenExpiredException expired)
            {
                context.Response.Headers.Append("Token-Expired", expired.Expires.ToUniversalTime().ToString("o"));
            }

            await Task.CompletedTask;
        };

        // Subscribe to the OnChallenge event
        OnChallenge = async (JwtBearerChallengeContext context) =>
        {
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AdminScheme\"");
            await Task.CompletedTask;
        };
    }

    /// <summary>Chuẩn hoá message thành 1 dòng ASCII để an toàn khi set HTTP header.</summary>
    private static string ToHeaderSafe(string? message)
    {
        if (string.IsNullOrEmpty(message))
            return string.Empty;

        var chars = message
            .Select(c => c is '\r' or '\n' or '\t' ? ' ' : c)
            .Where(c => c >= 0x20 && c < 0x7F)
            .ToArray();
        return new string(chars);
    }
}
