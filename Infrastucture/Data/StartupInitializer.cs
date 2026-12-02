using Domain.Constants;
using Domain.Entity;
using Infrastucture.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastucture.Data;

/// <summary>
/// Migration + seed role + bootstrap SuperAdmin lúc startup.
/// Trước đây nằm inline trong LaundryAPI/Program.cs; giữ ở Infrastructure để API là composition root mỏng.
/// </summary>
public static class StartupInitializer
{
    public static async Task InitializeDatabaseAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<LaundryDbContext>();
        db.Database.Migrate();

        var tenantDb = services.GetRequiredService<AppTenantDbContext>();
        tenantDb.Database.Migrate();

        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var roleName in new[]
                 {
                     Roles.SuperAdmin,
                     Roles.UserRoot,
                     Roles.Admin,
                     Roles.Manager,
                     Roles.Employee,
                     Roles.Customer
                 })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
        }

        // Tạo SuperAdmin duy nhất lúc bootstrap từ cấu hình (bỏ qua nếu đã tồn tại).
        // Không set Seed:SuperAdmin:* → bỏ qua (vẫn tạo được admin qua tenant seeder).
        var adminEmail = configuration["Seed:SuperAdmin:Email"];
        var adminPassword = configuration["Seed:SuperAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin != null)
            return;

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

        await userManager.AddToRoleAsync(admin, Roles.SuperAdmin);
    }
}
