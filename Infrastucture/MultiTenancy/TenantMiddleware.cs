using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Resolve tenant từ subdomain của Host header.
    /// VD: tiemgiatui.klaundry.com → identifier = "tiemgiatui"
    ///
    /// Dev local: thêm vào C:\Windows\System32\drivers\etc\hosts
    ///   127.0.0.1  tiemgiatui.klaundry.com
    ///
    /// Có thể tắt tính năng này bằng cách đặt MultiTenancy:Enabled = false trong appsettings.json
    /// → toàn bộ request sẽ dùng DefaultConnection (1 database chung)
    /// </summary>
    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TenantMiddleware> _logger;
        private readonly IConfiguration _configuration;

        public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger, IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var multiTenancyEnabled = string.Equals(_configuration["MultiTenancy:Enabled"], "true", StringComparison.OrdinalIgnoreCase);

            if (multiTenancyEnabled)
            {
                var identifier = ResolveSubdomain(context.Request.Host.Host);

                if (identifier is not null)
                {
                    var store = context.RequestServices.GetRequiredService<TenantStore>();
                    var tenant = await store.FindByIdentifierAsync(identifier, context.RequestAborted);

                    if (tenant is not null)
                    {
                        var currentTenant = context.RequestServices.GetRequiredService<CurrentTenant>();
                        //chổ này check currentTenant đã được set chưa, nếu chưa thì set, nếu đã set thì không set lại
                        if (!currentTenant.IsResolved)
                        {
                            currentTenant.Set(tenant);
                        }
                    }
                }
            }

            await _next(context);
        }

        /// <summary>
        /// Tách subdomain từ hostname.
        /// "tiemgiatui.klaundry.com" → "tiemgiatui"
        /// "localhost" hoặc "klaundry.com" → null (không đủ 3 phần)
        /// </summary>
        private static string? ResolveSubdomain(string host)
        {
            //muốn testDB thì chỉnh chổ này
            host = "tiemgiatui";
            return host;

            var parts = host.Split('.');

            if (parts.Length < 3) return null;

            var subdomain = parts[0];

            if (string.IsNullOrWhiteSpace(subdomain) || subdomain == "www")
                return null;
            return subdomain;
        }
    }
}
