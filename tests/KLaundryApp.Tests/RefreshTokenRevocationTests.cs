using Application.Common.Abstractions;
using Domain.Entity;
using Infrastucture.Data;
using Infrastucture.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Thu hồi session khi cửa hàng bị tắt/hết hạn: revoke đúng token của company, không đụng
/// company khác và token admin (CompanyId null).
/// Gated giống TenantIsolationDbTests: chỉ chạy khi có LAUNDRY_IT_CONNECTION.
/// </summary>
public class RefreshTokenRevocationTests
{
    private static readonly string? BaseConnectionString =
        Environment.GetEnvironmentVariable("LAUNDRY_IT_CONNECTION");

    [Fact]
    public async Task RevokeAllForCompany_RevokesOnlyTargetCompanyActiveTokens()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString))
            return; // gated — xem summary của class

        var dbName = "klaundry_rt_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            await using (var schema = NewContext(testConnectionString))
                await schema.Database.EnsureCreatedAsync();

            var companyA = Guid.NewGuid();
            var companyB = Guid.NewGuid();
            var now = DateTime.UtcNow;

            await using (var db = NewContext(testConnectionString))
            {
                db.RefreshTokens.AddRange(
                    NewToken("a-active", companyA, now.AddDays(1)),
                    NewToken("a-revoked", companyA, now.AddDays(1), revokedAt: now.AddMinutes(-1)),
                    NewToken("b-active", companyB, now.AddDays(1)),
                    NewToken("admin-token", null, now.AddDays(1)));
                await db.SaveChangesAsync();
            }

            await using (var db = NewContext(testConnectionString))
                await new RefreshTokenService(db, new StubJwtService()).RevokeAllForCompanyAsync(companyA);

            await using (var db = NewContext(testConnectionString))
            {
                var tokens = await db.RefreshTokens.ToDictionaryAsync(t => t.Token);

                Assert.NotNull(tokens["a-active"].RevokedAt);
                Assert.NotNull(tokens["a-revoked"].RevokedAt);
                Assert.Null(tokens["b-active"].RevokedAt);
                Assert.Null(tokens["admin-token"].RevokedAt);
            }
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private static RefreshToken NewToken(string token, Guid? companyId, DateTime expiresAt, DateTime? revokedAt = null)
        => new()
        {
            Token = token,
            TokenType = "app",
            UserId = "user",
            CompanyId = companyId,
            ExpiresAt = expiresAt,
            RevokedAt = revokedAt
        };

    private static LaundryDbContext NewContext(string connectionString)
        => new(new DbContextOptionsBuilder<LaundryDbContext>().UseNpgsql(connectionString).Options);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class StubJwtService : IJwtService
    {
        public string GenerateAdminToken(ApplicationUser user, List<string> permissions) => "admin";
        public string GenerateAppToken(ApplicationUser user, string companyId, string companyName, List<string> permissions) => "app";
        public string GenerateRefreshToken() => Guid.NewGuid().ToString("N");
    }
}
