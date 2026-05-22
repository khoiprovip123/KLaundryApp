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
                entity.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            base.OnModelCreating(builder);
        }
    }

    /// <summary>Design-time factory để chạy migration cho AppTenantDbContext.</summary>
    public class AppTenantDbContextDesignFactory : IDesignTimeDbContextFactory<AppTenantDbContext>
    {
        public AppTenantDbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<AppTenantDbContext>()
                .UseSqlServer(
                    "Server=.\\;User Id=sa;Password=123123;Initial Catalog=LaundrySharedDB;" +
                    "Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;")
                .Options;

            return new AppTenantDbContext(options);
        }
    }
}
