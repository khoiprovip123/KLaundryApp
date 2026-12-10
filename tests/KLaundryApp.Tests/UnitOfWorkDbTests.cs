using Domain.Entity;
using Infrastucture.Data;
using Infrastucture.Repository;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Integration test cho EfUnitOfWork (transaction wrapper): service/repository vẫn
/// SaveChanges bình thường trong transaction của [Uow]; commit ghi bền vững + idempotent,
/// rollback huỷ mọi thay đổi đã save trong transaction, commit-failure tự rollback,
/// Commit khi chưa Begin fail-loud, Rollback khi chưa Begin là no-op.
///
/// Gated như TenantIsolationDbTests: chỉ chạy khi env LAUNDRY_IT_CONNECTION trỏ tới PostgreSQL.
/// Không set env → test no-op.
/// </summary>
public class UnitOfWorkDbTests
{
    private static readonly string? BaseConnectionString =
        Environment.GetEnvironmentVariable("LAUNDRY_IT_CONNECTION");

    [Fact]
    public async Task Commit_Persists_And_Is_Idempotent()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString)) return;

        var dbName = "klaundry_uow_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            await using (var seedDb = NewContext(testConnectionString))
                await seedDb.Database.EnsureCreatedAsync();

            var db = NewContext(testConnectionString);
            var uow = new EfUnitOfWork(new DbContextProvider<LaundryDbContext>(db));

            await uow.BeginTransactionAsync();
            await uow.BeginTransactionAsync(); // idempotent
            db.Companies.Add(NewCompany("uow-commit-test"));
            await db.SaveChangesAsync();
            await uow.CommitAsync();
            await uow.CommitAsync(); // idempotent
            await uow.RollbackAsync(); // sau commit — no-op

            await using (var verify = NewContext(testConnectionString))
                Assert.Equal(1, await verify.Companies.CountAsync(c => c.CompanyName == "uow-commit-test"));
        }
        finally
        {
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Rollback_Discards_Changes()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString)) return;

        var dbName = "klaundry_uow_rb_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            await using (var db = NewContext(testConnectionString))
                await db.Database.EnsureCreatedAsync();

            var db2 = NewContext(testConnectionString);
            var uow = new EfUnitOfWork(new DbContextProvider<LaundryDbContext>(db2));

            await uow.BeginTransactionAsync();
            db2.Companies.Add(NewCompany("uow-rollback-test"));
            await db2.SaveChangesAsync();
            await uow.RollbackAsync();

            await using (var verify = NewContext(testConnectionString))
                Assert.Equal(0, await verify.Companies.CountAsync(c => c.CompanyName == "uow-rollback-test"));
        }
        finally
        {
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Rollback_WithoutBegin_Is_NoOp_And_Commit_WithoutBegin_Throws()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString)) return;

        var dbName = "klaundry_uow_nop_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            await using (var db = NewContext(testConnectionString))
                await db.Database.EnsureCreatedAsync();

            var uow = new EfUnitOfWork(new DbContextProvider<LaundryDbContext>(NewContext(testConnectionString)));
            await uow.RollbackAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitAsync());
        }
        finally
        {
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Commit_Failure_Rolls_Back_And_Nothing_Persists()
    {
        if (string.IsNullOrWhiteSpace(BaseConnectionString)) return;

        var dbName = "klaundry_uow_fail_" + Guid.NewGuid().ToString("N");
        var adminConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = "postgres" }.ConnectionString;
        var testConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString) { Database = dbName }.ConnectionString;

        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{dbName}\"");
        try
        {
            await using (var seedDb = NewContext(testConnectionString))
                await seedDb.Database.EnsureCreatedAsync();

            var db = NewContext(testConnectionString);
            var uow = new EfUnitOfWork(new DbContextProvider<LaundryDbContext>(db));

            await uow.BeginTransactionAsync();
            // CompanyName bắt buộc (not null) — SaveChanges phải văng
            db.Companies.Add(new Company { OwnerName = "T", Phone = "0", Active = true, SubscriptionStartDate = DateTime.UtcNow });
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => uow.CommitAsync());

            await using (var verify = NewContext(testConnectionString))
                Assert.Equal(0, await verify.Companies.CountAsync(c => c.OwnerName == "T"));
        }
        finally
        {
            await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private static Company NewCompany(string name)
        => new() { CompanyName = name, OwnerName = "T", Phone = "0", Active = true, SubscriptionStartDate = DateTime.UtcNow };

    private static LaundryDbContext NewContext(string connectionString)
        => new(new DbContextOptionsBuilder<LaundryDbContext>().UseNpgsql(connectionString).Options, tenantContext: null);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
