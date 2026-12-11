using System.Security.Claims;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.Queries;
using LHK.Share.Users;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Công nợ phải tính bằng GROUP BY / SUM ở SQL (GetDebtors, GetCustomerDebt) —
/// test này vừa kiểm số liệu vừa khẳng định projection dịch được sang PostgreSQL.
/// Gated giống TenantIsolationDbTests — chỉ chạy khi có LAUNDRY_IT_CONNECTION.
/// </summary>
public class FinanceDebtDbTests
{
    private static readonly string? BaseConnectionString =
        Environment.GetEnvironmentVariable("LAUNDRY_IT_CONNECTION");

    [Fact]
    public async Task DebtQueries_AggregateInSql_GroupedPerPartner()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString))
            return; // gated — xem summary của class

        var dbName = "klaundry_fd_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            var company = new Company
            {
                CompanyName = "Test Shop",
                OwnerName = "Owner",
                Phone = "0900000000",
                Active = true,
                SubscriptionStartDate = DateTime.UtcNow
            };
            var companyId = company.Id;
            var tenantContext = new TenantContext(new FakeCurrentUser(companyId));

            await using (var schema = NewContext(testConnectionString, tenantContext))
                await schema.Database.EnsureCreatedAsync();

            Guid partnerAId, partnerBId, debtOrderAId;

            await using (var db = NewContext(testConnectionString, tenantContext))
            {
                var partnerA = new Partner { CompanyId = companyId, Ref = "PA", Name = "Khách A", NameNoSign = "Khach A", DisplayName = "[PA]Khách A001", Phone = "0900000001" };
                var partnerB = new Partner { CompanyId = companyId, Ref = "PB", Name = "Khách B", NameNoSign = "Khach B", DisplayName = "[PB]Khách B002", Phone = "0900000002" };
                partnerAId = partnerA.Id;
                partnerBId = partnerB.Id;
                db.Companies.Add(company);
                db.Partners.AddRange(partnerA, partnerB);

                // A: 1 đơn nợ 70k (tổng 100k đã trả 30k) + 1 đơn đã trả đủ 50k.
                var debtOrder = NewOrder(companyId, partnerAId, total: 100000, paid: 30000);
                debtOrderAId = debtOrder.Id;
                db.Orders.Add(debtOrder);
                db.Orders.Add(NewOrder(companyId, partnerAId, total: 50000, paid: 50000));
                // B: 1 đơn nợ 200k.
                db.Orders.Add(NewOrder(companyId, partnerBId, total: 200000, paid: 0));

                await db.SaveChangesAsync();
            }

            await using var readDb = NewContext(testConnectionString, tenantContext);
            var service = new FinanceReadService(readDb);

            var (rows, total) = await service.GetDebtorsAsync(50, 0, null, CancellationToken.None);
            Assert.Equal(2, total);
            Assert.Equal(2, rows.Count);

            var b = rows[0]; // nợ nhiều nhất đứng đầu
            Assert.Equal(partnerBId, b.PartnerId);
            Assert.Equal(200000m, b.Outstanding);
            Assert.Equal("Khách B", b.PartnerName);
            Assert.Equal("0900000002", b.Phone);

            var a = rows[1];
            Assert.Equal(partnerAId, a.PartnerId);
            // GetDebtors chỉ cộng các đơn còn nợ (khác GetCustomerDebt tính mọi đơn).
            Assert.Equal(100000m, a.TotalOrderValue);
            Assert.Equal(30000m, a.TotalPaid);
            Assert.Equal(70000m, a.Outstanding);

            var debtA = await service.GetCustomerDebtAsync(partnerAId, CancellationToken.None);
            Assert.NotNull(debtA);
            Assert.Equal(150000m, debtA!.TotalOrderValue);
            Assert.Equal(70000m, debtA.Outstanding);
            var only = Assert.Single(debtA.OutstandingOrders);            Assert.Equal(debtOrderAId, only.OrderId);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private static Order NewOrder(Guid companyId, Guid partnerId, decimal total, decimal paid)
        => new($"ORD-{Guid.NewGuid():N}"[..12], partnerId, null, null, null, OrderStatus.Delivered, PaymentStatus.Unpaid, null)
        {
            CompanyId = companyId,
            TotalPrice = total,
            DiscountAmount = 0,
            PaidAmount = paid,
            Residual = total - paid
        };

    private static LaundryDbContext NewContext(string connectionString, ITenantContext tenantContext)
        => new(new DbContextOptionsBuilder<LaundryDbContext>().UseNpgsql(connectionString).Options, tenantContext);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public FakeCurrentUser(Guid companyId) => CompanyId = companyId;

        public bool IsAuthenticated => true;
        public string? Id => null;
        public string? UserName => null;
        public string? Email => null;
        public string? PhoneNumber => null;
        public Guid? CompanyId { get; }
        public bool IsSuperAdmin => false;
        public string[] Roles => Array.Empty<string>();

        public Claim? FindClaim(string claimType) => null;
        public Claim[] FindClaims(string claimType) => Array.Empty<Claim>();
        public Claim[] GetAllClaims() => Array.Empty<Claim>();
        public bool IsInRole(string roleName) => false;
    }
}
