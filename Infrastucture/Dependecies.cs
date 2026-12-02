using Domain;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.MultiTenancy;
using Infrastucture.Persistence;
using Infrastucture.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastucture
{
    public static class Dependencies
    {
        public static void ConfigureInfraServices(this IServiceCollection services, IConfiguration configuration = null)
        {
            services.AddScoped(typeof(IAsyncRepository<>), typeof(EfRepository<>));
            services.AddScoped<ICatalogDbContextMigrationService, LaundryDbContextMigrationService>();

            services.AddMultiTenancy(configuration!);
        }

        // Chỉ bật log nhạy cảm ở Development — Production không được log giá trị query params
        private static readonly bool IsDevEnvironment =
            !string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Đăng ký toàn bộ hạ tầng Multi-tenancy:
        ///   - AppTenantDbContext  : Shared DB cố định — lưu danh sách tenant
        ///   - LaundryDbContext    : Per-tenant DB dynamic — connection string thay đổi theo request
        ///   - CurrentTenant / ICurrentTenant : Scoped, resolved bởi TenantMiddleware
        ///   - TenantStore        : Load tenant từ AppTenantDbContext
        /// </summary>
        private static IServiceCollection AddMultiTenancy(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddScoped<CurrentTenant>();
            services.AddScoped<ICurrentTenant>(sp => sp.GetRequiredService<CurrentTenant>());

            var sharedConnStr = configuration.GetConnectionString("TenantSharedConnection")
                ?? throw new InvalidOperationException("Thiếu connection string 'TenantSharedConnection'.");

            services.AddDbContext<AppTenantDbContext>(options =>
                options.UseNpgsql(sharedConnStr)
                       .ConfigureWarnings(warnings =>
                       {
                           warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning);
                           warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.QueryPossibleUnintendedUseOfEqualsWarning);
                       })
                       .EnableSensitiveDataLogging(IsDevEnvironment)
                       .EnableDetailedErrors(IsDevEnvironment));

            // 3. LaundryDbContext — dynamic theo tenant hiện tại
            //    - MultiTenancy:Enabled = true  → dùng connection string của tenant (per-tenant DB)
            //    - MultiTenancy:Enabled = false → luôn dùng DefaultConnection (1 DB chung)
            services.AddDbContext<LaundryDbContext>((sp, options) =>
            {
                var multiTenancyEnabled = string.Equals(configuration["MultiTenancy:Enabled"], "true", StringComparison.OrdinalIgnoreCase);

                string connStr;
                if (multiTenancyEnabled)
                {
                    var tenant = sp.GetRequiredService<ICurrentTenant>();
                    connStr = tenant.IsResolved
                        ? tenant.ConnectionString!
                        : configuration.GetConnectionString("DefaultConnection")!;
                }
                else
                {
                    connStr = configuration.GetConnectionString("DefaultConnection")!;
                }

                options.UseNpgsql(connStr)
                       .ConfigureWarnings(warnings =>
                       {
                           warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning);
                           warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.QueryPossibleUnintendedUseOfEqualsWarning);
                       })
                       .EnableSensitiveDataLogging(IsDevEnvironment)
                       .EnableDetailedErrors(IsDevEnvironment);
            });

            // 4. TenantStore — load tenant từ AppTenantDbContext theo subdomain/header/querystring
            services.AddScoped<TenantStore>();

            return services;
        }
    }
}

