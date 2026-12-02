using Application;
using Domain;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Infrastucture.MultiTenancy;
using Infrastucture.Persistence;
using Infrastucture.Repository;
using Infrastucture.Services;
using LaundryAPI.Filters;
using LHK.Share;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

try
{
    var services = builder.Services;
    var configuration = builder.Configuration;
    var environment = builder.Environment;

    // LaundryDbContext đăng ký dynamic trong AddMultiTenancy (Infrastucture/Dependecies.cs):
    // - Nếu tenant đã resolved → dùng connection string của tenant
    // - Nếu chưa resolved (startup/non-tenant request) → dùng DefaultConnection

    services.AddRouting(options => options.LowercaseUrls = true);

    services.ConfigureDomainServices(configuration);
    services.ConfigureInfraServices(configuration);
    services.ConfigureApplicationServices(configuration);

    // Đăng ký IHttpContextAccessor (cần cho CurrentPrincipalAccessor)
    services.AddHttpContextAccessor();

    // Đăng ký Security services (ICurrentUser, ICurrentPrincipalAccessor)
    services.AddUsersServices();

    builder.Services.AddScoped<IDbContextProvider<LaundryDbContext>, DbContextProvider<LaundryDbContext>>();
    services.AddScoped<IUnitOfWork, EfUnitOfWork>();


    services.AddCors(options =>
    {
        options.AddPolicy("DefaultCorsPolicy", policy =>
        {
            // Chỉ cho CORS từ origins cấu hình (Cors:AllowedOrigins).
            // Deploy chuẩn: frontend + API cùng origin qua nginx proxy → không cần CORS nào.
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            }
        });
    });

    // Rate limiting cho các endpoint auth (chống brute-force)
    services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1)
                }));
    });


    services.AddMediatR(cfg =>
    {
        // Nếu handler nằm trong project Application
        cfg.RegisterServicesFromAssemblies(Assembly.GetExecutingAssembly());
    });


    // Cấu hình Identity
    builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 8;

        // Khóa tạm account sau 5 lần sai liên tiếp (dùng cùng CheckPasswordSignInAsync lockoutOnFailure: true)
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<LaundryDbContext>()
    .AddDefaultTokenProviders();



    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = null; // No default - controllers specify scheme
        options.DefaultChallengeScheme = null;
    })
    .AddJwtBearer("AdminScheme", options =>
    {
        var adminJwtSettings = builder.Configuration.GetSection("Jwt:Admin");
        if (string.IsNullOrWhiteSpace(adminJwtSettings["Key"]))
            throw new InvalidOperationException("Thiếu cấu hình Jwt:Admin:Key — set env Jwt__Admin__Key (xem .env.example)");
        var key = Convert.FromBase64String(adminJwtSettings["Key"]);

        options.RequireHttpsMetadata = environment.IsProduction();
        options.SaveToken = true;
        options.IncludeErrorDetails = !environment.IsProduction();

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,

            ValidIssuer = adminJwtSettings["Issuer"],
            ValidAudience = adminJwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };

        options.Events = new LaundryAPI.Authentication.AdminScheme.AdminJwtBearerEvents();
    })
    .AddJwtBearer("AppScheme", options =>
    {
        var appJwtSettings = builder.Configuration.GetSection("Jwt:App");
        if (string.IsNullOrWhiteSpace(appJwtSettings["Key"]))
            throw new InvalidOperationException("Thiếu cấu hình Jwt:App:Key — set env Jwt__App__Key (xem .env.example)");
        var key = Convert.FromBase64String(appJwtSettings["Key"]);

        options.RequireHttpsMetadata = environment.IsProduction();
        options.SaveToken = true;
        options.IncludeErrorDetails = !environment.IsProduction();

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,

            ValidIssuer = appJwtSettings["Issuer"],
            ValidAudience = appJwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };

        options.Events = new LaundryAPI.Authentication.AppScheme.AppJwtBearerEvents();
    });

    builder.Services.AddAuthorization(options =>
    {
        // Admin policy - requires AdminScheme and SuperAdmin
        options.AddPolicy("AdminOnly", policy =>
            policy.RequireAuthenticatedUser()
                  .AddAuthenticationSchemes("AdminScheme")
                  .RequireClaim("tokenType", "admin")
                  .RequireClaim(ClaimTypes.Role, "SuperAdmin"));

        // App policy - requires AppScheme and CompanyId
        options.AddPolicy("AppOnly", policy =>
            policy.RequireAuthenticatedUser()
                  .AddAuthenticationSchemes("AppScheme")
                  .RequireClaim("tokenType", "app")
                  .RequireClaim("companyId"));
    });

    // Đăng ký Resource Authorization Handler
    builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, LaundryAPI.Authorization.CompanyResourceAuthorizationHandler>();
    services.AddControllers(options =>
    {
        // Đăng ký Global Exception Filter
        options.Filters.Add<GlobalExceptionFilter>();
    });
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Laundry API",
            Version = "v1",
            Description = "API quản lý tiệm giặt ủi"
        });

        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Nhập token JWT dạng: Bearer {your token here}"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
        });
    });

    services.AddHealthChecks();

    // RoleSeederService temporarily disabled - causing migration conflicts
    // services.AddHostedService<RoleSeederService>();

    // Register JWT service
    services.AddScoped<LaundryAPI.Services.IJwtService, LaundryAPI.Services.JwtService>();
    services.AddScoped<LaundryAPI.Services.IRefreshTokenService, LaundryAPI.Services.RefreshTokenService>();

    var app = builder.Build();

    // Migration khi startup + bootstrap SuperAdmin (thay thế RoleSeederService và
    // các endpoint /UpdateMigrations, /CreateAdmin trước đây vốn public)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<LaundryDbContext>();
        db.Database.Migrate();

        var tenantDb = scope.ServiceProvider.GetRequiredService<AppTenantDbContext>();
        tenantDb.Database.Migrate();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var roleName in new[]
                 {
                     Domain.Constants.Roles.SuperAdmin,
                     Domain.Constants.Roles.UserRoot,
                     Domain.Constants.Roles.Admin,
                     Domain.Constants.Roles.Manager,
                     Domain.Constants.Roles.Employee,
                     Domain.Constants.Roles.Customer
                 })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
        }

        // Tạo SuperAdmin duy nhất lúc bootstrap từ cấu hình (bỏ qua nếu đã tồn tại).
        // Không set Seed:SuperAdmin:* → bỏ qua (vẫn tạo được admin qua tenant seeder).
        var adminEmail = configuration["Seed:SuperAdmin:Email"];
        var adminPassword = configuration["Seed:SuperAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    Active = true,
                    IsSuperAdmin = true,
                    IsUserRoot = true
                };
                var createResult = await userManager.CreateAsync(admin, adminPassword);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException(
                        "Không tạo được SuperAdmin lúc bootstrap: "
                        + string.Join("; ", createResult.Errors.Select(e => e.Description)));
                await userManager.AddToRoleAsync(admin, Domain.Constants.Roles.SuperAdmin);
            }
        }
    }

    // Pipeline
    if (environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // app.UseHttpsRedirection();
    app.UseCors("DefaultCorsPolicy");

    // Resolve tenant trước khi authenticate (để AppCatalogDbContext dùng đúng connection string)
    app.UseMiddleware<TenantMiddleware>();

    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    app.MapControllers();
    app.MapHealthChecks("/health");

    app.Lifetime.ApplicationStarted.Register(() =>
    {
        Console.WriteLine("==== APP READY ====");
    });

    app.Run();

}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("=== CRITICAL ERROR DURING STARTUP ===");
    Console.WriteLine(ex.ToString());
    Console.ResetColor();
    throw;
}
finally
{
}

