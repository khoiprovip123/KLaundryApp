using Infrastucture.Data;
using Infrastucture.MultiTenancy;
using Infrastucture.Persistence;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Application.Tenants
{
    /// <summary>
    /// Command tạo tenant mới: lưu Shared DB → tạo database → seed data → đánh dấu IsInitialized.
    /// </summary>
    public record CreateTenantCommand(
        /// <summary>Identifier ngắn gọn, dùng làm subdomain. VD: "nhakhoa"</summary>
        string Identifier,
        /// <summary>Tên hiển thị đầy đủ. VD: "Nha Khoa ABC"</summary>
        string Name,
        /// <summary>Hostname định tuyến đến tenant. VD: "nhakhoa.domain.com"</summary>
        string Hostname,
        string AdminEmail,
        string AdminPassword
    ) : IRequest<CreateTenantResult>;

    public record CreateTenantResult(bool Success, string Message, string? TenantId = null);

    public class CreateTenantCommandHandler : IRequestHandler<CreateTenantCommand, CreateTenantResult>
    {
        private readonly AppTenantDbContext _tenantDb;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CreateTenantCommandHandler> _logger;

        public CreateTenantCommandHandler(
            AppTenantDbContext tenantDb,
            IConfiguration configuration,
            ILogger<CreateTenantCommandHandler> logger)
        {
            _tenantDb = tenantDb;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<CreateTenantResult> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
        {
            // Validate
            if (string.IsNullOrWhiteSpace(request.Identifier) ||
                string.IsNullOrWhiteSpace(request.Hostname) ||
                string.IsNullOrWhiteSpace(request.AdminEmail))
                return new CreateTenantResult(false, "Identifier, Hostname và AdminEmail là bắt buộc.");

            // Kiểm tra trùng lặp
            var exists = await _tenantDb.Tenants
                .AnyAsync(t => t.Id == request.Identifier || t.Hostname == request.Hostname, cancellationToken);

            if (exists)
                return new CreateTenantResult(false, "Tenant với Identifier hoặc Hostname này đã tồn tại.");

            // Tạo connection string cho tenant (database riêng)
            var baseConnStr = _configuration.GetConnectionString("TenantBase")
                ?? throw new InvalidOperationException("Thiếu connection string 'TenantBase' trong appsettings.");

            var dbName = $"AppCatalog_{request.Identifier}";
            var tenantConnStr = BuildTenantConnectionString(baseConnStr, dbName);

            // Lưu tenant vào Shared DB (chưa IsInitialized)
            var tenant = new TenantEntity
            {
                Id = request.Identifier,
                Name = request.Name,
                Hostname = request.Hostname,
                ConnectionString = tenantConnStr,
                IsInitialized = false,
                CreatedAt = DateTime.UtcNow
            };

            _tenantDb.Tenants.Add(tenant);
            await _tenantDb.SaveChangesAsync(cancellationToken);

            // Tạo database + migrate + seed
            try
            {
                await ProvisionTenantAsync(tenant, request, cancellationToken);

                tenant.IsInitialized = true;
                await _tenantDb.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Tenant '{TenantId}' đã được tạo thành công với database '{DbName}'.", tenant.Id, dbName);
                return new CreateTenantResult(true, "Tạo tenant thành công.", tenant.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi khởi tạo database cho tenant '{TenantId}'.", tenant.Id);

                // Rollback: xoá tenant record khỏi Shared DB
                _tenantDb.Tenants.Remove(tenant);
                await _tenantDb.SaveChangesAsync(CancellationToken.None);

                // Lấy message chi tiết nhất (đào sâu InnerException)
                var detail = GetDeepestMessage(ex);
                return new CreateTenantResult(false, $"Lỗi khởi tạo: {detail}");
            }
        }

        private async Task ProvisionTenantAsync(
            TenantEntity tenant,
            CreateTenantCommand request,
            CancellationToken cancellationToken)
        {
            // Tạo LaundryDbContext trỏ thẳng vào database của tenant (bypass DI)
            var options = new DbContextOptionsBuilder<LaundryDbContext>()
                .UseSqlServer(tenant.ConnectionString)
                .Options;

            await using var tenantDb = new LaundryDbContext(options);

            // Tạo schema (chạy tất cả pending migrations của LaundryDbContext)
            await tenantDb.Database.MigrateAsync(cancellationToken);

            // Seed dữ liệu cơ bản
            var seeder = new TenantSeeder(tenantDb);
            await seeder.SeedAsync(
                tenantName: tenant.Name,
                adminEmail: request.AdminEmail,
                adminPassword: request.AdminPassword,
                cancellationToken: cancellationToken);
        }

        /// <summary>Đào sâu InnerException để lấy message gốc từ SQL Server.</summary>
        private static string GetDeepestMessage(Exception ex)
        {
            var current = ex;
            while (current.InnerException is not null)
                current = current.InnerException;
            return current.Message;
        }

        /// <summary>
        /// Thay Initial Catalog trong base connection string bằng tên DB của tenant.
        /// </summary>
        private static string BuildTenantConnectionString(string baseConnStr, string dbName)
        {
            var builder = new SqlConnectionStringBuilder(baseConnStr)
            {
                InitialCatalog = dbName
            };
            return builder.ConnectionString;
        }
    }
}
