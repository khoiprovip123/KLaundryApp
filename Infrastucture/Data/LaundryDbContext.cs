using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.EntityConfigurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastucture.Data
{
    /// <summary>
    /// DbContext chỉ lo persistence: entity configuration + global query filter (đọc).
    /// Tenant scope lấy từ ITenantContext (không phụ thuộc authorization/IWorkContext).
    /// Write-side isolation nằm ở <see cref="Infrastucture.Persistence.TenantIsolationInterceptor"/>.
    /// </summary>
    public class LaundryDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        private readonly ITenantContext? _tenantContext;

        // Tenant hiện tại (claim company, hoặc explicit scope khi đã authorize cross-tenant).
        // Filter đọc giá trị này tại thời điểm query, không capture hằng số lúc build model.
        public Guid? CurrentCompanyId => _tenantContext?.CompanyId;

        public LaundryDbContext(DbContextOptions<LaundryDbContext> options, ITenantContext? tenantContext = null)
            : base(options)
        {
            _tenantContext = tenantContext;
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
        public DbSet<Refund> Refunds { get; set; }
        public DbSet<FinanceCategory> FinanceCategories { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<OtherIncome> OtherIncomes { get; set; }
        public DbSet<LoyaltyProgram> LoyaltyPrograms { get; set; }
        public DbSet<LoyaltyAccount> LoyaltyAccounts { get; set; }
        public DbSet<LoyaltyTransaction> LoyaltyTransactions { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<CustomerReward> CustomerRewards { get; set; }
        public DbSet<RewardRedemption> RewardRedemptions { get; set; }
        public DbSet<PromotionUsage> PromotionUsages { get; set; }
        public DbSet<PrintDocumentTemplate> PrintDocumentTemplates { get; set; }
        public DbSet<PrintDocumentTemplateVersion> PrintDocumentTemplateVersions { get; set; }
        public DbSet<PrintPaperProfile> PrintPaperProfiles { get; set; }
        public DbSet<PrintTemplateAssignment> PrintTemplateAssignments { get; set; }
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
            builder.ApplyConfiguration(new RefundConfiguration());
            builder.ApplyConfiguration(new FinanceCategoryConfiguration());
            builder.ApplyConfiguration(new ExpenseConfiguration());
            builder.ApplyConfiguration(new OtherIncomeConfiguration());
            builder.ApplyConfiguration(new LoyaltyProgramConfiguration());
            builder.ApplyConfiguration(new LoyaltyAccountConfiguration());
            builder.ApplyConfiguration(new LoyaltyTransactionConfiguration());
            builder.ApplyConfiguration(new PromotionConfiguration());
            builder.ApplyConfiguration(new CustomerRewardConfiguration());
            builder.ApplyConfiguration(new RewardRedemptionConfiguration());
            builder.ApplyConfiguration(new PromotionUsageConfiguration());
            builder.ApplyConfiguration(new PrintDocumentTemplateConfiguration());
            builder.ApplyConfiguration(new PrintDocumentTemplateVersionConfiguration());
            builder.ApplyConfiguration(new PrintPaperProfileConfiguration());
            builder.ApplyConfiguration(new PrintTemplateAssignmentConfiguration());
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
            builder.Entity<ServiceCategory>().HasQueryFilter(TenantFilter<ServiceCategory>());
            builder.Entity<Payment>().HasQueryFilter(TenantFilter<Payment>());
            builder.Entity<PaymentOrder>().HasQueryFilter(TenantFilter<PaymentOrder>());
            builder.Entity<Refund>().HasQueryFilter(TenantFilter<Refund>());
            builder.Entity<FinanceCategory>().HasQueryFilter(TenantFilter<FinanceCategory>());
            builder.Entity<Expense>().HasQueryFilter(TenantFilter<Expense>());
            builder.Entity<OtherIncome>().HasQueryFilter(TenantFilter<OtherIncome>());
            builder.Entity<LoyaltyProgram>().HasQueryFilter(TenantFilter<LoyaltyProgram>());
            builder.Entity<LoyaltyAccount>().HasQueryFilter(TenantFilter<LoyaltyAccount>());
            builder.Entity<LoyaltyTransaction>().HasQueryFilter(TenantFilter<LoyaltyTransaction>());
            builder.Entity<Promotion>().HasQueryFilter(TenantFilter<Promotion>());
            builder.Entity<CustomerReward>().HasQueryFilter(TenantFilter<CustomerReward>());
            builder.Entity<RewardRedemption>().HasQueryFilter(TenantFilter<RewardRedemption>());
            builder.Entity<PromotionUsage>().HasQueryFilter(TenantFilter<PromotionUsage>());
            builder.Entity<PermissionGroup>().HasQueryFilter(TenantFilter<PermissionGroup>());
            builder.Entity<IRSequence>().HasQueryFilter(TenantFilter<IRSequence>());

            // PrintTemplate: template global (CompanyId null) dùng chung cho mọi company.
            builder.Entity<PrintTemplate>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && (e.CompanyId == null || e.CompanyId == CurrentCompanyId));

            // Printing module: template / version / paper global (CompanyId null) dùng chung;
            // assignment luôn company-scoped.
            builder.Entity<PrintDocumentTemplate>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && (e.CompanyId == null || e.CompanyId == CurrentCompanyId));
            builder.Entity<PrintDocumentTemplateVersion>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && (e.CompanyId == null || e.CompanyId == CurrentCompanyId));
            builder.Entity<PrintPaperProfile>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && (e.CompanyId == null || e.CompanyId == CurrentCompanyId));
            builder.Entity<PrintTemplateAssignment>().HasQueryFilter(TenantFilter<PrintTemplateAssignment>());

            // Child entity không có CompanyId: lọc qua quan hệ cha (PermissionGroup).
            builder.Entity<EmployeePermissionGroup>()
                .HasQueryFilter(e => CurrentCompanyId != null
                    && e.PermissionGroup.CompanyId == CurrentCompanyId);
        }

        private System.Linq.Expressions.Expression<Func<TEntity, bool>> TenantFilter<TEntity>()
            where TEntity : class, ICompanyOwnedEntity
            => e => CurrentCompanyId != null && e.CompanyId == CurrentCompanyId;
    }

    /// <summary>
    /// Design-time factory cho `dotnet ef` (migrations add/script). KHÔNG chứa credential:
    /// ưu tiên env ConnectionStrings__DefaultConnection (Production/CI), fallback local không mật khẩu.
    /// `migrations add` chỉ build model nên không cần kết nối thật.
    /// </summary>
    public class CatalogDbContextDesignFactory : IDesignTimeDbContextFactory<LaundryDbContext>
    {
        public LaundryDbContext CreateDbContext(string[] args)
        {
            var connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=LaundrySharedDB;Username=postgres;Password=123123";

            var optionsBuilder = new DbContextOptionsBuilder<LaundryDbContext>()
                .UseNpgsql(connectionString);

            return new LaundryDbContext(optionsBuilder.Options);
        }
    }
}
