using System.Security.Claims;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.Persistence;
using Infrastucture.Services;
using LHK.Share.Users;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Integration test chạy trên PostgreSQL thật: chứng minh tenant A không thể đọc, sửa, xóa
/// dữ liệu của tenant B; và cross-tenant chỉ hoạt động trong explicit tenant scope.
///
/// Gated: chỉ chạy khi env LAUNDRY_IT_CONNECTION trỏ tới một PostgreSQL (role có quyền CREATE DATABASE).
/// Ví dụ:
///   docker run --rm -d -p 55432:5432 -e POSTGRES_PASSWORD=test postgres:alpine
///   LAUNDRY_IT_CONNECTION="Host=localhost;Port=55432;Database=postgres;Username=postgres;Password=test" \
///     dotnet test --filter FullyQualifiedName~TenantIsolationDbTests
/// Không set env → test no-op (môi trường không có DB).
/// </summary>
public class TenantIsolationDbTests
{
    private static readonly string? BaseConnectionString =
        Environment.GetEnvironmentVariable("LAUNDRY_IT_CONNECTION");

    [Fact]
    public async Task TenantA_CannotReadUpdateDelete_TenantB_Data_And_ExplicitScope_Works()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString))
            return; // gated — xem summary của class

        var dbName = "klaundry_it_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            var companyA = new Company { CompanyName = "A", OwnerName = "A", Phone = "0", Active = true, SubscriptionStartDate = DateTime.UtcNow };
            var companyB = new Company { CompanyName = "B", OwnerName = "B", Phone = "0", Active = true, SubscriptionStartDate = DateTime.UtcNow };

            // Schema
            await using (var schema = NewContext(testConnectionString, tenantContext: null, intercept: false))
                await schema.Database.EnsureCreatedAsync();

            // Seed: company registry + 1 order cho mỗi tenant (mỗi tenant ghi trong scope của mình).
            var orderB = NewOrder(companyB.Id);
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyA.Id)), intercept: true))
            {
                db.Companies.AddRange(companyA, companyB);
                db.Orders.Add(NewOrder(companyA.Id));
                await db.SaveChangesAsync();
            }
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyB.Id)), intercept: true))
            {
                db.Orders.Add(orderB);
                await db.SaveChangesAsync();
            }

            // ── READ: tenant A chỉ thấy dữ liệu của A; truy vấn theo Id của B trả null ──
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyA.Id)), intercept: true))
            {
                var visibleCompanyIds = await db.Orders.Select(o => o.CompanyId).ToListAsync();
                Assert.Equal(new Guid?[] { companyA.Id }, visibleCompanyIds);

                Assert.Null(await db.Orders.FirstOrDefaultAsync(o => o.Id == orderB.Id));
            }

            // ── UPDATE: A load được dòng của B bằng IgnoreQueryFilters (tấn công có chủ đích)
            //    nhưng SaveChanges bị interceptor chặn ──
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyA.Id)), intercept: true))
            {
                var victim = await db.Orders.IgnoreQueryFilters().FirstAsync(o => o.Id == orderB.Id);
                victim.Notes = "hacked-by-A";

                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
            }

            // ── DELETE: A xóa dòng của B → bị chặn ──
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyA.Id)), intercept: true))
            {
                var victim = await db.Orders.IgnoreQueryFilters().FirstAsync(o => o.Id == orderB.Id);
                db.Remove(victim);

                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
            }

            // Dữ liệu của B còn nguyên sau các nỗ lực tấn công.
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyB.Id)), intercept: true))
            {
                var intact = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderB.Id);
                Assert.NotNull(intact);
                Assert.Null(intact!.Notes);
            }

            // ── Cross-tenant hợp lệ: Application authorize (SuperAdmin) rồi mở ITenantScope
            //    cho target company. TenantScope tự chặn user thường mở scope sang company khác. ──
            var tenantContext = new TenantContext(new FakeCurrentUser(companyA.Id, isSuperAdmin: true));
            await using (var db = NewContext(testConnectionString, tenantContext, intercept: true))
            {
                using (tenantContext.Begin(companyB.Id))
                {
                    await new CompanyDataMaintenanceService(db)
                        .DeleteCompanyDataAsync(companyB.Id, CancellationToken.None);
                }
            }

            // B bị xóa sạch, A không bị ảnh hưởng.
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyB.Id)), intercept: true))
            {
                Assert.False(await db.Orders.AnyAsync());
            }
            await using (var db = NewContext(testConnectionString, new TenantContext(new FakeCurrentUser(companyA.Id)), intercept: true))
            {
                Assert.True(await db.Orders.AnyAsync());
            }
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private static LaundryDbContext NewContext(string connectionString, ITenantContext? tenantContext, bool intercept)
    {
        var builder = new DbContextOptionsBuilder<LaundryDbContext>().UseNpgsql(connectionString);
        if (intercept && tenantContext is not null)
            builder.AddInterceptors(new TenantIsolationInterceptor(tenantContext, new FakeCurrentUser(null)));

        return new LaundryDbContext(builder.Options, tenantContext);
    }

    private static Order NewOrder(Guid companyId)
        => new("ORDER-1", null, null, null, null, null, null, null) { CompanyId = companyId };

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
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
