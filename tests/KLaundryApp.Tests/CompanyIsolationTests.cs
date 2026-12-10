using System.Security.Claims;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.Persistence;
using LHK.Share.Users;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Kiểm chứng cơ chế tenant isolation ở tầng EF Core:
/// global query filter đọc company theo từng DbContext instance và write-guard (SaveChangesInterceptor)
/// chặn ghi chéo company. Không cần database thật: model + SQL generation + guard chạy trước khi kết nối.
/// </summary>
public class CompanyIsolationTests
{
    private static LaundryDbContext CreateContext(Guid? companyId)
        => CreateContextFor(new TenantContext(new FakeCurrentUser(companyId)));

    private static LaundryDbContext CreateContextFor(TenantContext tenantContext)
    {
        var options = new DbContextOptionsBuilder<LaundryDbContext>()
            // Timeout=1: các test "guard cho phép" sẽ chạm DB (không có) — không chờ lâu.
            .UseNpgsql("Host=localhost;Port=5432;Database=unused;Username=unused;Password=unused;Timeout=1")
            .AddInterceptors(new TenantIsolationInterceptor(tenantContext, new FakeCurrentUser(null)))
            .Options;

        return new(options, tenantContext);
    }

    private static Order NewOrder(Guid? companyId = null)
        => new("ORDER-1", null, null, null, null, null, null, null) { CompanyId = companyId };

    [Theory]
    [InlineData(typeof(Order))]
    [InlineData(typeof(OrderItem))]
    [InlineData(typeof(Partner))]
    [InlineData(typeof(Service))]
    [InlineData(typeof(Payment))]
    [InlineData(typeof(PaymentOrder))]
    [InlineData(typeof(Refund))]
    [InlineData(typeof(FinanceCategory))]
    [InlineData(typeof(Expense))]
    [InlineData(typeof(OtherIncome))]
    [InlineData(typeof(LoyaltyProgram))]
    [InlineData(typeof(LoyaltyAccount))]
    [InlineData(typeof(LoyaltyTransaction))]
    [InlineData(typeof(Promotion))]
    [InlineData(typeof(CustomerReward))]
    [InlineData(typeof(RewardRedemption))]
    [InlineData(typeof(PromotionUsage))]
    [InlineData(typeof(PermissionGroup))]
    [InlineData(typeof(PrintTemplate))]
    [InlineData(typeof(IRSequence))]
    [InlineData(typeof(EmployeePermissionGroup))]
    public void TenantOwnedEntities_HaveQueryFilter(Type entityType)
    {
        using var db = CreateContext(Guid.NewGuid());

        var entity = db.Model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.NotNull(entity!.GetQueryFilter());
    }

    [Theory]
    [InlineData(typeof(ApplicationUser))]
    [InlineData(typeof(Company))]
    [InlineData(typeof(RefreshToken))]
    public void AuthAndGlobalEntities_AreNotFiltered(Type entityType)
    {
        using var db = CreateContext(Guid.NewGuid());

        var entity = db.Model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.Null(entity!.GetQueryFilter());
    }

    [Fact]
    public void Filter_ReadsCurrentContextInstance_NotFirstBuiltModel()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();

        using var dbA = CreateContext(companyA);
        // Build model lần đầu bằng context của company A.
        _ = dbA.Model;

        using var dbB = CreateContext(companyB);

        var sqlA = dbA.Orders.ToQueryString();
        var sqlB = dbB.Orders.ToQueryString();

        Assert.True(
            sqlA.Contains(companyA.ToString()) && !sqlA.Contains(companyB.ToString()),
            $"SQL của company A không dùng đúng company hiện tại:\n{sqlA}");
        Assert.True(
            sqlB.Contains(companyB.ToString()) && !sqlB.Contains(companyA.ToString()),
            $"Model bị cache dùng company cũ (fail-open):\n{sqlB}");
    }

    [Fact]
    public void Filter_WithoutCompany_ReturnsNoTenantRows()
    {
        using var db = CreateContext(null);

        var sql = db.Orders.ToQueryString();

        // Fail-closed: filter sinh điều kiện False khi không có company,
        // KHÔNG được trả toàn bộ Orders.
        Assert.Contains("WHERE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("False", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Filter_TenantA_QueryByTenantB_Id_CannotMatch()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var tenantBOrderId = Guid.NewGuid();

        using var dbA = CreateContext(companyA);

        // Dù biết chính xác Id của bản ghi tenant B, filter vẫn AND thêm CompanyId = A
        // nên điều kiện không thể đúng với dòng của B.
        var sql = dbA.Orders.Where(o => o.Id == tenantBOrderId).ToQueryString();

        Assert.Contains(companyA.ToString(), sql);
        Assert.DoesNotContain(companyB.ToString(), sql);
    }

    [Fact]
    public void ChildEntity_FilterTranslates_ForDirectAndIncludeQueries()
    {
        using var db = CreateContext(Guid.NewGuid());

        var direct = db.EmployeePermissionGroups.ToQueryString();
        var include = db.PermissionGroups
            .Include(g => g.EmployeePermissionGroups)
            .ToQueryString();

        Assert.Contains("EmployeePermissionGroups", direct);
        Assert.Contains("EmployeePermissionGroups", include);
    }

    [Fact]
    public void WriteGuard_RejectsAddingToAnotherCompany()
    {
        using var db = CreateContext(Guid.NewGuid());
        db.Orders.Add(NewOrder(Guid.NewGuid()));

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void WriteGuard_RejectsModifyingAnotherCompany()
    {
        using var db = CreateContext(Guid.NewGuid());
        var order = NewOrder(Guid.NewGuid());
        db.Attach(order);
        db.Entry(order).State = EntityState.Modified;

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void WriteGuard_RejectsDeletingAnotherCompany()
    {
        using var db = CreateContext(Guid.NewGuid());
        var order = NewOrder(Guid.NewGuid());
        db.Attach(order);
        db.Remove(order);

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void WriteGuard_RejectsAnyCompanyWrite_WithoutTenantScope()
    {
        // Không có CompanyId (user thông thường thiếu claim HOẶC background job chưa mở scope):
        // fail-closed với mọi thao tác ghi company-owned — kể cả Add kèm CompanyId tường minh.
        using var db = CreateContext(null);
        db.Orders.Add(NewOrder());

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void WriteGuard_RejectsSystemModifyWithoutTenantContext()
    {
        using var db = CreateContext(null);
        var order = NewOrder(Guid.NewGuid());
        db.Attach(order);
        db.Entry(order).State = EntityState.Modified;

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void WriteGuard_RejectsChangingCompanyId()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        using var db = CreateContext(companyA);
        var order = NewOrder(companyA);
        db.Attach(order);
        var entry = db.Entry(order);
        entry.State = EntityState.Modified;
        entry.Property(nameof(ICompanyOwnedEntity.CompanyId)).CurrentValue = companyB;
        entry.Property(nameof(ICompanyOwnedEntity.CompanyId)).IsModified = true;

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void ExplicitTenantScope_SwitchesFilter_AndRestoresAfterDispose()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        // SuperAdmin (endpoint đã authorize) — người duy nhất được chuyển scope sang company khác.
        var tenantContext = new TenantContext(new FakeCurrentUser(companyA, isSuperAdmin: true));

        using var db = CreateContextFor(tenantContext);

        Assert.Contains(companyA.ToString(), db.Orders.ToQueryString());

        // Cross-tenant sau khi Application authorize: filter chuyển sang company B.
        using (tenantContext.Begin(companyB))
        {
            Assert.Contains(companyB.ToString(), db.Orders.ToQueryString());
            Assert.DoesNotContain(companyA.ToString(), db.Orders.ToQueryString());
        }

        // Dispose scope → trở về claim company A.
        Assert.Contains(companyA.ToString(), db.Orders.ToQueryString());
    }

    [Fact]
    public void ExplicitTenantScope_AllowsAuthorizedCrossTenantWrite()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var tenantContext = new TenantContext(new FakeCurrentUser(companyA, isSuperAdmin: true));

        using var db = CreateContextFor(tenantContext);

        // Ngoài scope: không được ghi dữ liệu của B.
        db.Orders.Add(NewOrder(companyB));
        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
        db.ChangeTracker.Clear();

        // Trong explicit scope: guard cho phép (SaveChanges sẽ đi tiếp tới DB và fail vì
        // không có kết nối — lỗi KHÔNG còn là UnauthorizedAccessException).
        using (tenantContext.Begin(companyB))
        {
            db.Orders.Add(NewOrder(companyB));
            var ex = Record.Exception(() => db.SaveChanges());
            Assert.NotNull(ex);
            Assert.IsNotType<UnauthorizedAccessException>(ex);
        }
    }

    [Fact]
    public void TenantScope_Begin_RequiresSuperAdminOrOwnCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();

        // User thường: không mở được scope sang company khác.
        var user = new TenantContext(new FakeCurrentUser(companyA));
        Assert.Throws<UnauthorizedAccessException>(() => user.Begin(companyB));

        // Company của chính mình: hợp lệ (no-op).
        using (user.Begin(companyA)) { }

        // SuperAdmin: được phép.
        var admin = new TenantContext(new FakeCurrentUser(null, isSuperAdmin: true));
        using (admin.Begin(companyB)) { }
    }

    [Fact]
    public void BackgroundJob_WithoutPrincipal_CannotScopeOrWriteTenantData()
    {
        // Background job (Kafka consumer, hosted service): không có HTTP principal →
        // CompanyId null, IsSuperAdmin false. Phải fail-closed cả scope lẫn ghi.
        var tenantContext = new TenantContext(new FakeCurrentUser(null));

        Assert.Throws<UnauthorizedAccessException>(() => tenantContext.Begin(Guid.NewGuid()));

        using var db = CreateContextFor(tenantContext);
        db.Orders.Add(NewOrder(Guid.NewGuid()));
        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    [Fact]
    public void Include_FilteredRelationships_KeepTenantScope()
    {
        using var db = CreateContext(Guid.NewGuid());

        // Mỗi nav có query filter riêng; SQL phải có predicate tenant cho TỪNG bảng được join.
        const string tenantPredicate = "CompanyId\" = @__ef_filter__CurrentCompanyId";

        // Order → Partner: filter ở cả Orders lẫn subquery Partners.
        var orderSql = db.Orders.Include(o => o.Partner).ToQueryString();
        Assert.True(
            CountOccurrences(orderSql, tenantPredicate) >= 2,
            $"Include(Partner) thiếu filter tenant ở phía Partner:\n{orderSql}");

        // Payment → PaymentOrder → Order: filter ở cả 3 bảng.
        var paymentSql = db.Payments
            .Include(p => p.PaymentOrders)
            .ThenInclude(po => po.Order)
            .ToQueryString();
        Assert.True(
            CountOccurrences(paymentSql, tenantPredicate) >= 3,
            $"Include(PaymentOrder→Order) thiếu filter tenant ở một phía:\n{paymentSql}");
    }

    [Fact]
    public void EveryDomainEntity_IsEitherTenantFiltered_OrExplicitlyAllowlisted()
    {
        // Audit khoá: entity mới trong Domain.Entity buộc phải phân loại rõ —
        // company-owned (phải có filter) hoặc nằm trong allowlist unfiltered có lý do.
        var allowlistedUnfiltered = new HashSet<Type>
        {
            typeof(Company),      // registry global
            typeof(RefreshToken), // cần đọc trước khi có claim (refresh flow)
            typeof(ApplicationUser), // cần đọc trước khi có claim (login flow)
            typeof(ApplicationRole),
        };

        // Child không có CompanyId nhưng PHẢI có filter qua parent.
        var childFilteredThroughParent = new HashSet<Type>
        {
            typeof(EmployeePermissionGroup),
        };

        var domainEntityTypes = typeof(BaseEntity).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t => typeof(BaseEntity).IsAssignableFrom(t)
                        || t == typeof(ApplicationUser)
                        || t == typeof(ApplicationRole))
            .ToList();

        using var db = CreateContext(Guid.NewGuid());

        foreach (var clrType in domainEntityTypes)
        {
            var entityType = db.Model.FindEntityType(clrType);
            Assert.NotNull(entityType);

            var isCompanyOwned = typeof(ICompanyOwnedEntity).IsAssignableFrom(clrType);
            if (isCompanyOwned || childFilteredThroughParent.Contains(clrType))
            {
                Assert.NotNull(entityType!.GetQueryFilter());
            }
            else if (!allowlistedUnfiltered.Contains(clrType))
            {
                Assert.Fail(
                    $"Entity '{clrType.Name}' không có CompanyId và chưa được phân loại: " +
                    "thêm query filter hoặc đưa vào allowlist unfiltered kèm lý do.");
            }
        }
    }

    [Fact]
    public void Repository_DoesNotExposeRawSqlOrBulkBypass()
    {
        var methods = typeof(Infrastucture.Repository.EfRepository<Order>)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var banned in new[] { "SqlQuery", "ExcuteSqlCommandAsync", "ExecuteSqlCommandAsync", "BulkInsertAsync", "BulkUpdateAsync", "BulkDeleteAsync", "BulkInsertOrUpdateAsync" })
        {
            Assert.DoesNotContain(banned, methods);
        }
    }

    private static int CountOccurrences(string text, string needle)
    {
        var count = 0;
        for (var i = text.IndexOf(needle, StringComparison.Ordinal);
             i >= 0;
             i = text.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public FakeCurrentUser(Guid? companyId, bool isSuperAdmin = false)
        {
            CompanyId = companyId;
            IsSuperAdmin = isSuperAdmin;
        }

        public bool IsAuthenticated => CompanyId.HasValue || IsSuperAdmin;
        public string? Id => null;
        public string? UserName => null;
        public string? Email => null;
        public string? PhoneNumber => null;
        public Guid? CompanyId { get; }
        public bool IsSuperAdmin { get; }
        public string[] Roles => Array.Empty<string>();

        public Claim? FindClaim(string claimType) => null;
        public Claim[] FindClaims(string claimType) => Array.Empty<Claim>();
        public Claim[] GetAllClaims() => Array.Empty<Claim>();
        public bool IsInRole(string roleName) => false;
    }
}
