using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using LaundryAPI.Extensions;

namespace LaundryAPI.Authentication.AppScheme;

public class AppJwtBearerEvents : JwtBearerEvents
{
    public AppJwtBearerEvents()
    {
        // Subscribe to the OnTokenValidated event
        OnTokenValidated = async (TokenValidatedContext context) =>
        {
            // Validate tokenType is "app"
            var tokenType = context.Principal?.GetTokenType();
            if (tokenType != "app")
            {
                context.Fail("Invalid token type for App scheme");
                return;
            }

            // Validate CompanyId exists (MANDATORY for App tokens)
            var companyId = context.Principal?.GetCompanyId();
            if (string.IsNullOrEmpty(companyId))
            {
                context.Fail("Invalid token: missing companyId claim");
                return;
            }

            // Validate CompanyId is a valid GUID
            if (!Guid.TryParse(companyId, out _))
            {
                context.Fail("Invalid token: companyId is not a valid GUID");
                return;
            }

            await Task.CompletedTask;
        };

        // Subscribe to the OnAuthenticationFailed event
        OnAuthenticationFailed = async (AuthenticationFailedContext context) =>
        {
            context.Response.Headers.Append("Token-Error", context.Exception.Message);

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
            context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AppScheme\"");
            await Task.CompletedTask;
        };
    }
}
