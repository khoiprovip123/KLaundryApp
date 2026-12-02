using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using LHK.Share.Users;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Kiểm chứng cơ chế tenant isolation ở tầng EF Core:
/// global query filter đọc company theo từng DbContext instance và write-guard chặn ghi chéo company.
/// Không cần database thật: model + SQL generation + guard chạy trước khi kết nối.
/// </summary>
public class CompanyIsolationTests
{
    private static readonly DbContextOptions<LaundryDbContext> Options =
        new DbContextOptionsBuilder<LaundryDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=unused;Username=unused;Password=unused")
            .Options;

    private static LaundryDbContext CreateContext(Guid? companyId, bool isAuthenticated = true, bool isSuperAdmin = false)
        => new(Options, new FakeWorkContext(companyId, isAuthenticated, isSuperAdmin));

    private static Order NewOrder(Guid? companyId = null)
        => new("ORDER-1", null, null, null, null, null, null, null) { CompanyId = companyId };

    [Theory]
    [InlineData(typeof(Order))]
    [InlineData(typeof(OrderItem))]
    [InlineData(typeof(Partner))]
    [InlineData(typeof(Service))]
    [InlineData(typeof(Payment))]
    [InlineData(typeof(PaymentOrder))]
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
    public void WriteGuard_RejectsAuthenticatedUserWithoutCompany()
    {
        using var db = CreateContext(null, isAuthenticated: true, isSuperAdmin: false);
        db.Orders.Add(NewOrder());

        Assert.Throws<UnauthorizedAccessException>(() => db.SaveChanges());
    }

    private sealed class FakeWorkContext : IWorkContext
    {
        public FakeWorkContext(Guid? companyId, bool isAuthenticated, bool isSuperAdmin)
        {
            CompanyId = companyId;
            IsAuthenticated = isAuthenticated;
            IsSuperAdmin = isSuperAdmin;
        }

        public IServiceProvider ServiceProvider => null!;
        public ICurrentUser CurrentUser => null!;
        public T GetService<T>() where T : class => null!;
        public T? GetServiceOrDefault<T>() where T : class => null;
        public string? UserId => null;
        public Guid? CompanyId { get; }
        public bool IsSuperAdmin { get; }
        public bool IsAuthenticated { get; }
    }
}
