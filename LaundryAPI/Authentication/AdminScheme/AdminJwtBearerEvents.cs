using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Security.Claims;

namespace LaundryAPI.Authentication.AdminScheme;

public class AdminJwtBearerEvents : JwtBearerEvents
{
    public override Task OnTokenValidated(TokenValidatedContext context)
    {
        // Validate tokenType is "admin"
        var tokenType = context.Principal?.GetTokenType();
        if (tokenType != "admin")
        {
            context.Fail("Invalid token type for Admin scheme");
            return Task.CompletedTask;
        }

        // Validate role is SuperAdmin
        var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
        if (role != "SuperAdmin")
        {
            context.Fail("Access denied: SuperAdmin only");
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    public override Task OnAuthenticationFailed(AuthenticationFailedContext context)
    {
        context.Response.Headers.Append("Token-Error", context.Exception.Message);

        if (context.Exception is SecurityTokenExpiredException expired)
        {
            context.Response.Headers.Append("Token-Expired", expired.Expires.ToUniversalTime().ToString("o"));
        }

        return Task.CompletedTask;
    }

    public override Task OnChallenge(JwtBearerChallengeContext context)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AdminScheme\"");
        return Task.CompletedTask;
    }
}
