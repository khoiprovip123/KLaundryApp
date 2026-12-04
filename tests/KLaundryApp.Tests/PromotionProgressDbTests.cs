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
/// Tiến độ ưu đãi company-wide tính từ đơn Delivered (không thêm bảng):
/// đếm đúng lượt theo khách, bỏ đơn chưa hoàn thành, kèm số thưởng đã cấp.
/// Gated giống TenantIsolationDbTests — chỉ chạy khi có LAUNDRY_IT_CONNECTION.
/// </summary>
public class PromotionProgressDbTests
{
    private static readonly string? BaseConnectionString =
        Environment.GetEnvironmentVariable("LAUNDRY_IT_CONNECTION");

    [Fact]
    public async Task PromotionProgress_CountsDeliveredOrdersPerCustomer_AndRewardsIssued()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString))
            return; // gated — xem summary của class

        var dbName = "klaundry_pp_" + Guid.NewGuid().ToString("N");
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

            Guid partnerAId, partnerBId, promotionId;

            await using (var db = NewContext(testConnectionString, tenantContext))
            {
                var partnerA = new Partner { CompanyId = companyId, Ref = "PA", Name = "Khách A", NameNoSign = "Khach A", DisplayName = "[PA]Khách A001", Phone = "0900000001" };
                var partnerB = new Partner { CompanyId = companyId, Ref = "PB", Name = "Khách B", NameNoSign = "Khach B", DisplayName = "[PB]Khách B002", Phone = "0900000002" };
                var promotion = new Promotion
                {
                    CompanyId = companyId,
                    Name = "Giặt 2 tặng quà",
                    Status = PromotionStatus.Active,
                    ConditionType = PromotionConditionType.OrderCount,
                    ConditionCount = 2,
                    RewardType = PromotionRewardType.Voucher,
                    RewardValue = 10000
                };

                partnerAId = partnerA.Id;
                partnerBId = partnerB.Id;
                promotionId = promotion.Id;

                db.Companies.Add(company);
                db.Partners.AddRange(partnerA, partnerB);
                db.Promotions.Add(promotion);

                db.Orders.AddRange(
                    NewOrder(companyId, partnerAId, OrderStatus.Delivered),
                    NewOrder(companyId, partnerAId, OrderStatus.Delivered),
                    NewOrder(companyId, partnerAId, OrderStatus.Received), // chưa hoàn thành → không tính
                    NewOrder(companyId, partnerBId, OrderStatus.Delivered));

                db.CustomerRewards.Add(new CustomerReward
                {
                    CompanyId = companyId,
                    PartnerId = partnerAId,
                    PromotionId = promotionId,
                    RewardType = PromotionRewardType.Voucher,
                    RewardValue = 10000,
                    Code = "RW-TEST-1",
                    Status = RewardStatus.Available,
                    IssuedAt = DateTime.UtcNow
                });

                await db.SaveChangesAsync();
            }

            await using var readDb = NewContext(testConnectionString, tenantContext);
            var rows = await new PromotionReadService(readDb)
                .GetPromotionCustomerProgressAsync(promotionId, CancellationToken.None);

            Assert.Equal(2, rows.Count);

            var a = Assert.Single(rows, r => r.PartnerId == partnerAId);
            Assert.Equal(2, a.CurrentValue);       // 2 đơn Delivered, bỏ đơn Received
            Assert.Equal(2, a.TargetValue);
            Assert.True(a.Reached);
            Assert.Equal(1, a.RewardIssuedCount);
            Assert.Equal("Khách A", a.PartnerName);

            var b = Assert.Single(rows, r => r.PartnerId == partnerBId);
            Assert.Equal(1, b.CurrentValue);
            Assert.False(b.Reached);
            Assert.Equal(0, b.RewardIssuedCount);

            // Màn khách hàng dùng GetCustomerProgressAsync — cùng lỗi dịch IsMilestone() trước đây.
            var perCustomer = await new PromotionReadService(readDb)
                .GetCustomerProgressAsync(partnerAId, CancellationToken.None);
            var progress = Assert.Single(perCustomer);
            Assert.Equal(2, progress.CurrentValue);
            Assert.Equal(2, progress.TargetValue);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private static Order NewOrder(Guid companyId, Guid partnerId, string status)
        => new($"ORD-{Guid.NewGuid():N}"[..12], partnerId, null, null, null, status, PaymentStatus.Unpaid, null)
        {
            CompanyId = companyId,
            TotalPrice = 100000,
            DiscountAmount = 0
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
