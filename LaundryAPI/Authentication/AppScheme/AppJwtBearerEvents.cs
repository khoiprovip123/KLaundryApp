using Domain.Service;
using Infrastucture.Caching;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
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
            if (!Guid.TryParse(companyId, out var companyGuid))
            {
                context.Fail("Invalid token: companyId is not a valid GUID");
                return;
            }

            // Cửa hàng bị tắt hoạt động hoặc hết hạn → chặn ngay cả access token còn hạn.
            // Đây là điểm huỷ session phía server: admin chỉ cần đổi trạng thái, request kế tiếp bị 401.
            // Cache qua IDistributedCache (memory 1-pod / Redis multi-pod) — CompanyService.UpdateAsync tự invalidate;
            // TTL 30s chặn cả race request đang chờ commit.
            var services = context.HttpContext.RequestServices;
            var cache = services.GetRequiredService<IDistributedCache>();
            var companyService = services.GetRequiredService<ICompanyService>();
            var state = await cache.GetOrSetAsync(
                CacheKeys.CompanyActive(companyGuid),
                async () =>
                {
                    var c = await companyService.GetByIdAsync(companyGuid);
                    return c == null ? null : new CompanyActiveState(c.Active, c.PeriodLockDate);
                },
                TimeSpan.FromSeconds(30));
            if (state == null || !state.Active)
            {
                context.Fail("Access denied: Company is inactive");
                return;
            }
            if (state.PeriodLockDate.HasValue && state.PeriodLockDate.Value < DateTime.UtcNow)
            {
                context.Fail("Access denied: Subscription expired");
                return;
            }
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
            context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AppScheme\"");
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
