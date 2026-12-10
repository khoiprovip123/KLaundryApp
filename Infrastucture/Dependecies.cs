using Application.Common.Abstractions;
using Application.Companies.Abstractions;
using Application.Dashboard.Abstractions;
using Application.Employees.Abstractions;
using Application.IRSequences.Abstractions;
using Application.Orders.Abstractions;
using Application.Partners.Abstractions;
using Application.Promotions.Abstractions;
using Application.Refunds.Abstractions;
using Application.Payments.Abstractions;
using Application.PermissionGroups.Abstractions;
using Application.Printing.Abstractions;
using Application.PrintTemplates.Abstractions;
using Application.Reports.Abstractions;
using Application.Services.Abstractions;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.EventBus;
using Infrastucture.MultiTenancy;
using Infrastucture.Persistence;
using Infrastucture.Persistence.Services;
using Infrastucture.Queries;
using Infrastucture.Rendering.Printing;
using Infrastucture.Repository;
using Infrastucture.Services;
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

            // Write-side services — impl ở Infrastucture/Persistence/Services
            // (interface khai báo ở Domain.Service).
            services.AddScoped<IPartnerService, PartnerService>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IIRSequenceService, IRSequenceService>();
            services.AddScoped<IServiceService, ServiceService>();
            services.AddScoped<IPermissionGroupService, PermissionGroupService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IPrintTemplateService, PrintTemplateService>();
            services.AddScoped<IPaymentOrderService, PaymentOrderService>();

            // Đăng ký WorkContext để quản lý IServiceProvider và ICurrentUser (impl ở Domain.Service)
            services.AddScoped<IWorkContext, WorkContext>();

            // ─── Kafka EventBus (Infrastucture/EventBus) ─────────────────────────
            services.AddKafkaEventBus(registry =>
            {
                // Đăng ký tất cả event types cần xử lý.
                // Thêm dòng registry.Register<XxxEvent>() khi có event mới.
                registry.Register<UserCreatedEvent>();
            });

            // Read services (CQRS read side) — interface ở Application, impl EF ở Infrastructure.
            services.AddScoped<IOrderReadService, OrderReadService>();
            services.AddScoped<IPaymentReadService, PaymentReadService>();
            services.AddScoped<IPartnerReadService, PartnerReadService>();
            services.AddScoped<IServiceReadService, ServiceReadService>();
            services.AddScoped<Application.ServiceCategories.Abstractions.IServiceCategoryReadService, Queries.ServiceCategoryReadService>();
            services.AddScoped<Domain.Service.IServiceCategoryService, Persistence.Services.ServiceCategoryService>();
            services.AddScoped<IEmployeeReadService, EmployeeReadService>();
            services.AddScoped<IPermissionGroupReadService, PermissionGroupReadService>();
            services.AddScoped<ICompanyReadService, CompanyReadService>();
            services.AddScoped<IPrintTemplateReadService, PrintTemplateReadService>();
            services.AddScoped<IDashboardReadService, DashboardReadService>();
            services.AddScoped<IReportReadService, ReportReadService>();
            services.AddScoped<IRefundReadService, RefundReadService>();
            services.AddScoped<Application.Finance.Abstractions.IFinanceReadService, FinanceReadService>();
            services.AddScoped<Application.Loyalty.Abstractions.ILoyaltyReadService, LoyaltyReadService>();
            services.AddScoped<Application.Promotions.Abstractions.IPromotionReadService, PromotionReadService>();
            services.AddScoped<Application.Loyalty.OrderLoyaltyService>();
            services.AddScoped<Application.Promotions.OrderPromotionService>();
            services.AddScoped<ICompanyDataMaintenanceService, CompanyDataMaintenanceService>();
            services.AddScoped<IIRSequenceReadService, Queries.IRSequenceReadService>();
            services.AddScoped<IOrderPrintRenderer, Rendering.OrderPrintRenderer>();
            // Printing module (template/version/paper/assignment + Scriban renderer)
            services.AddMemoryCache();

            // IDistributedCache backend: Redis khi có Redis:ConnectionString (multi-pod),
            // không thì in-memory (1 pod). Code phía trên không đổi khi scale.
            var redisConn = configuration?["Redis:ConnectionString"];
            if (!string.IsNullOrWhiteSpace(redisConn))
                services.AddStackExchangeRedisCache(o => o.Configuration = redisConn);
            else
                services.AddDistributedMemoryCache();

            services.AddScoped<LaundryInvoiceDataProvider>();
            services.AddScoped<IPrintDocumentDefinition, LaundryInvoiceDefinition>();
            services.AddScoped<IPrintDocumentRegistry, PrintDocumentRegistry>();
            services.AddSingleton<IPrintTemplateValidator, ScribanPrintTemplateValidator>();
            services.AddScoped<IPrintRenderer, ScribanPrintRenderer>();
            services.AddScoped<Application.Common.Abstractions.IExcelExportService, Rendering.ExcelExportService>();

            // Auth token services — interface ở Application.Common.Abstractions, impl EF/JWT ở đây.
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();

            // MédiatR handlers chuyển về Infrastructure (vd. CreateTenantCommand) cần được scan.
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(MultiTenancy.CreateTenantCommand).Assembly));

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

            // Tenant context cho LaundryDbContext: 1 instance scoped, đọc = ITenantContext,
            // mở cross-tenant scope = ITenantScope (chỉ code đã authorize ở Application gọi).
            services.AddScoped<TenantContext>();
            services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
            services.AddScoped<ITenantScope>(sp => sp.GetRequiredService<TenantContext>());
            services.AddScoped<TenantIsolationInterceptor>();
            services.AddScoped<UtcDateTimeParameterInterceptor>();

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
                       .AddInterceptors(
                           sp.GetRequiredService<TenantIsolationInterceptor>(),
                           sp.GetRequiredService<UtcDateTimeParameterInterceptor>())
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

        /// <summary>
        /// Extension method đăng ký toàn bộ Kafka EventBus infrastructure:
        /// Registry, Dispatcher, Producer (IEventBus), Consumer (BackgroundService) và Handlers.
        /// (Dời từ Domain/Dependecies.cs — đã xoá file đó.)
        /// </summary>
        private static IServiceCollection AddKafkaEventBus(
            this IServiceCollection services,
            Action<KafkaEventRegistry> configureRegistry)
        {
            // 1. Registry - Singleton: bảng ánh xạ EventName -> Type, không thay đổi sau startup
            var registry = new KafkaEventRegistry();
            configureRegistry(registry);
            services.AddSingleton(registry);

            // 2. EventDispatcher - Singleton: tạo scope bên trong mỗi lần dispatch
            services.AddSingleton<EventDispatcher>();

            // 3. IEventBus (Producer) - Singleton: IProducer của Confluent.Kafka là thread-safe
            services.AddSingleton<IEventBus, KafkaEventBus>();

            // 4. Consumer - BackgroundService chạy suốt vòng đời app
            services.AddHostedService<KafkaConsumerService>();

            // 5. Handlers - Scoped để có thể inject DbContext, repository, v.v.
            services.AddScoped<IEventHandler<UserCreatedEvent>, UserCreatedEventHandler>();
            // TODO: đăng ký handler mới ở đây khi thêm event mới

            return services;
        }
    }
}

