using System;
using Infrastucture.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastucture.Persistence
{
    /// <summary>
    /// Shared DbContext - Lưu danh sách tất cả tenant.
    /// Sử dụng connection string "TenantSharedConnection" trong appsettings.json.
    /// </summary>
    public class AppTenantDbContext : DbContext
    {
        public AppTenantDbContext(DbContextOptions<AppTenantDbContext> options) : base(options) { }

        public DbSet<TenantEntity> Tenants { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<TenantEntity>(entity =>
            {
                entity.ToTable("Tenants");
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Id).HasMaxLength(100);
                entity.Property(t => t.Name).HasMaxLength(200).IsRequired();
                entity.Property(t => t.Hostname).HasMaxLength(300).IsRequired();
                entity.HasIndex(t => t.Hostname).IsUnique();
                entity.Property(t => t.ConnectionString).HasMaxLength(1000).IsRequired();
                entity.Property(t => t.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            });

            base.OnModelCreating(builder);
        }
    }

    /// <summary>
    /// Design-time factory để chạy migration cho AppTenantDbContext. KHÔNG chứa credential:
    /// ưu tiên env ConnectionStrings__TenantSharedConnection, fallback local không mật khẩu.
    /// </summary>
    public class AppTenantDbContextDesignFactory : IDesignTimeDbContextFactory<AppTenantDbContext>
    {
        public AppTenantDbContext CreateDbContext(string[] args)
        {
            var connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__TenantSharedConnection")
                ?? "Host=localhost;Port=5432;Database=LaundrySharedDB";

            var options = new DbContextOptionsBuilder<AppTenantDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            return new AppTenantDbContext(options);
        }
    }
}
