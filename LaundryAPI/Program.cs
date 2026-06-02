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
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System;
using System.Reflection;
using System.Text;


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
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod());
    });


    services.AddMediatR(cfg =>
    {
        // Nếu handler nằm trong project Application
        cfg.RegisterServicesFromAssemblies(Assembly.GetExecutingAssembly());
    });


    // Cấu hình Identity
    builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<LaundryDbContext>()
    .AddDefaultTokenProviders();



    var jwtSettings = builder.Configuration.GetSection("Jwt");
    // Giải mã Base64 để lấy key thực (tránh dùng bytes của chuỗi Base64)
    var key = Convert.FromBase64String(jwtSettings["Key"]);

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false; // chỉ bật false khi dev
        options.SaveToken = true;
        options.IncludeErrorDetails = true; // Hiện chi tiết lỗi khi dev
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,

            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };

        // Nhật ký lỗi xác thực để debug 401
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                context.Response.Headers.Append("Token-Error", context.Exception.Message);
                if (context.Exception is SecurityTokenExpiredException expired)
                {
                    context.Response.Headers.Append("Token-Expired", expired.Expires.ToUniversalTime().ToString("o"));
                }
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.AddAuthorization(options =>
    {
        LaundryAPI.Authorization.Policies.ConfigurePolicies(options);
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

    var app = builder.Build();

    // Migrations are already applied via SQL scripts
    // using (var scope = app.Services.CreateScope())
    // {
    //     var db = scope.ServiceProvider.GetRequiredService<LaundryDbContext>();
    //     db.Database.Migrate();
    // }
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

