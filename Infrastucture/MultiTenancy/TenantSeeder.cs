using Domain.Entity;
using Infrastucture.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Seed dữ liệu tối thiểu cho database của tenant mới:
    ///   - Default roles (Admin, Manager, Employee, Customer)
    ///   - Company record
    ///   - Admin user (IsUserRoot = true)
    /// </summary>
    public class TenantSeeder
    {
        private readonly LaundryDbContext _db;

        public TenantSeeder(LaundryDbContext db)
        {
            _db = db;
        }

        public async Task SeedAsync(
            string tenantName,
            string adminEmail,
            string adminPassword,
            CancellationToken cancellationToken = default)
        {
            await SeedRolesAsync(cancellationToken);
            var company = await SeedCompanyAsync(tenantName, cancellationToken);
            await SeedAdminUserAsync(adminEmail, adminPassword, company.Id, cancellationToken);
        }

        // ── Roles ───────────────────────────────────────────────────────────────

        private async Task SeedRolesAsync(CancellationToken cancellationToken)
        {
            var defaultRoles = new[] { "Admin", "Manager", "Employee", "Customer" };

            foreach (var roleName in defaultRoles)
            {
                if (!await _db.Roles.AnyAsync(r => r.Name == roleName, cancellationToken))
                {
                    _db.Roles.Add(new ApplicationRole
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = roleName,
                        NormalizedName = roleName.ToUpperInvariant(),
                        ConcurrencyStamp = Guid.NewGuid().ToString()
                    });
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        // ── Company ─────────────────────────────────────────────────────────────

        private async Task<Company> SeedCompanyAsync(string tenantName, CancellationToken cancellationToken)
        {
            var existing = await _db.Companies.FirstOrDefaultAsync(cancellationToken);
            if (existing is not null)
                return existing;

            // Id và DateCreated được khởi tạo tự động trong constructor BaseEntity
            // CreatedById = null vì admin user chưa tồn tại tại thời điểm seed company
            var company = new Company
            {
                CompanyName = tenantName,
                Active = true,
                SubscriptionStartDate = DateTime.UtcNow,
                OwnerName = "Admin",
                Phone = "0909090909",
                // PeriodLockDate = DateTime.UtcNow.AddDays(30),
                CreatedById = null
            };

            _db.Companies.Add(company);
            await _db.SaveChangesAsync(cancellationToken);

            return company;
        }

        // ── Admin User ──────────────────────────────────────────────────────────

        private async Task SeedAdminUserAsync(
            string adminEmail,
            string adminPassword,
            Guid companyId,
            CancellationToken cancellationToken)
        {
            if (await _db.Users.AnyAsync(u => u.Email == adminEmail, cancellationToken))
                return;

            var adminRole = await _db.Roles
                .FirstOrDefaultAsync(r => r.Name == "Admin", cancellationToken)
                ?? throw new InvalidOperationException("Role Admin chưa được seed.");

            var hasher = new PasswordHasher<ApplicationUser>();

            var adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = adminEmail,
                NormalizedUserName = adminEmail.ToUpperInvariant(),
                Email = adminEmail,
                NormalizedEmail = adminEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                IsUserRoot = true,
                Active = true,
                CompanyId = companyId,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            };

            adminUser.PasswordHash = hasher.HashPassword(adminUser, adminPassword);

            _db.Users.Add(adminUser);
            _db.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = adminUser.Id,
                RoleId = adminRole.Id
            });

            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
