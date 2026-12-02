using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.EntityConfigurations;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Infrastucture.Data
{
    public class LaundryDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>, IDbContext
    {
        private readonly IConfiguration _configuration;
        private readonly IWorkContext? _workContext;

        // Company hiện tại lấy từ claim đã xác thực (ICurrentUser.CompanyId), theo scope request.
        // Filter đọc giá trị này tại thời điểm query, không capture hằng số lúc build model.
        public Guid? CurrentCompanyId => _workContext?.CompanyId;

        public LaundryDbContext(DbContextOptions<LaundryDbContext> options, IWorkContext? workContext = null)
            : base(options)
        {
            _workContext = workContext;
        }


        //Cho phép gọi hàm SQL trong LINQ an toàn, tối ưu
        [DbFunction("DATE_PART", IsBuiltIn = true)]
        public static double? DatePart(string datePartArg, DateTime? date)
            => throw new NotSupportedException();



        #region DBSets
        public DbSet<Company> Companies { get; set; }
        public DbSet<Partner> Partners { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
		public DbSet<IRSequence> IRSequences { get; set; }
        public DbSet<PermissionGroup> PermissionGroups { get; set; }
        public DbSet<EmployeePermissionGroup> EmployeePermissionGroups { get; set; }
        public DbSet<PrintTemplate> PrintTemplates { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        #endregion

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.ApplyConfiguration(new ApplicationUserConfiguration());
            builder.ApplyConfiguration(new OrderConfiguration());
            builder.ApplyConfiguration(new OrderItemConfiguration());
            builder.ApplyConfiguration(new CompanyConfiguration());
            builder.ApplyConfiguration(new PartnerConfiguration());
            builder.ApplyConfiguration(new ServiceConfiguration());
            builder.ApplyConfiguration(new PaymentConfiguration());
			builder.ApplyConfiguration(new IRSequenceConfiguration());
            builder.ApplyConfiguration(new PermissionGroupConfiguration());
            builder.ApplyConfiguration(new EmployeePermissionGroupConfiguration());
            builder.ApplyConfiguration(new PrintTemplateConfiguration());
            builder.ApplyConfiguration(new PaymentOrderConfiguration());
            base.OnModelCreating(builder);

            ApplyCompanyQueryFilters(builder);
        }

        /// <summary>
        /// Fail-closed: khi không có company context, filter trả 0 bản ghi thay vì toàn bộ dữ liệu.
        /// ApplicationUser / RefreshToken cố ý không filter vì cần truy cập trước khi có claim
        /// (login, refresh token). Company là bảng registry global.
        /// </summary>
        private void ApplyCompanyQueryFilters(ModelBuilder builder)
        {
            builder.Entity<Order>().HasQueryFilter(TenantFilter<Order>());
            builder.Entity<OrderItem>().HasQueryFilter(TenantFilter<OrderItem>());
            builder.Entity<Partner>().HasQueryFilter(TenantFilter<Partner>());
            builder.Entity<Service>().HasQueryFilter(TenantFilter<Service>());
            builder.Entity<Payment>().HasQueryFilter(TenantFilter<Payment>());
            builder.Entity<PaymentOrder>().HasQueryFilter(TenantFilter<PaymentOrder>());
            builder.Entity<PermissionGroup>().HasQueryFilter(TenantFilter<PermissionGroup>());
            builder.Entity<IRSequence>().HasQueryFilter(TenantFilter<IRSequence>());

            // PrintTemplate: template global (CompanyId null) dùng chung cho mọi company.
            builder.Entity<PrintTemplate>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && (e.CompanyId == null || e.CompanyId == CurrentCompanyId));

            // Child entity không có CompanyId: lọc qua quan hệ cha (PermissionGroup).
            builder.Entity<EmployeePermissionGroup>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && e.PermissionGroup.CompanyId == CurrentCompanyId);
        }

        private System.Linq.Expressions.Expression<Func<TEntity, bool>> TenantFilter<TEntity>()
            where TEntity : class, ICompanyOwnedEntity
            => e => CurrentCompanyId != null && e.CompanyId == CurrentCompanyId;

        public override int SaveChanges()
        {
            EnforceCompanyIsolation();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            EnforceCompanyIsolation();
            return base.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Write-side isolation (query filter chỉ bảo vệ đọc).
        /// - App user có company: tự gán CompanyId khi thêm, chặn sửa/xóa chéo company,
        ///   không cho đổi CompanyId.
        /// - Không có company: chỉ cho phép system (seeder/startup) hoặc SuperAdmin
        ///   (endpoint admin đã authorize riêng). App user đã xác thực mà thiếu company → từ chối.
        /// </summary>
        private void EnforceCompanyIsolation()
        {
            var currentCompanyId = CurrentCompanyId;
            var hasCompany = currentCompanyId.HasValue;

            if (!hasCompany && _workContext is { IsAuthenticated: true, IsSuperAdmin: false })
                throw new UnauthorizedAccessException(
                    "Không xác định được cửa hàng của người dùng; từ chối ghi dữ liệu.");

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Entity is not ICompanyOwnedEntity owned)
                    continue;

                switch (entry.State)
                {
                    case EntityState.Added:
                        if (hasCompany)
                        {
                            if (owned.CompanyId.HasValue && owned.CompanyId != currentCompanyId)
                                throw new UnauthorizedAccessException("Không thể tạo dữ liệu cho cửa hàng khác.");
                            owned.CompanyId = currentCompanyId;
                        }
                        break;

                    case EntityState.Modified:
                        if (hasCompany)
                        {
                            var companyProperty = entry.Property(nameof(ICompanyOwnedEntity.CompanyId));
                            if (companyProperty.IsModified
                                && (Guid?)companyProperty.OriginalValue != owned.CompanyId)
                                throw new UnauthorizedAccessException("Không được thay đổi cửa hàng của dữ liệu.");

                            if (owned.CompanyId != currentCompanyId)
                                throw new UnauthorizedAccessException("Không thể sửa dữ liệu của cửa hàng khác.");
                        }
                        break;

                    case EntityState.Deleted:
                        if (hasCompany && owned.CompanyId != currentCompanyId)
                            throw new UnauthorizedAccessException("Không thể xóa dữ liệu của cửa hàng khác.");
                        break;
                }
            }
        }

        public Task<int> ExecuteSqlCommandAsync(string sql, params object[] parameters)
        {
            return Database.ExecuteSqlRawAsync(sql, parameters);
        }
    }

    public class CatalogDbContextDesignFactory : IDesignTimeDbContextFactory<LaundryDbContext>
    {
        public LaundryDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<LaundryDbContext>()
                .UseNpgsql("Host=localhost;Port=5432;Database=LaundryDB;Username=postgres;Password=123123");

            return new LaundryDbContext(optionsBuilder.Options);
        }
    }
}
