using Infrastucture.Data;
using Infrastucture.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class DatabaseController : ControllerBase
    {
        private readonly AppTenantDbContext _tenantDb;
        private readonly LaundryDbContext _laundryDb;
        private readonly IConfiguration _configuration;

        public DatabaseController(
            AppTenantDbContext tenantDb,
            LaundryDbContext laundryDb,
            IConfiguration configuration)
        {
            _tenantDb = tenantDb;
            _laundryDb = laundryDb;
            _configuration = configuration;
        }

        /// <summary>
        /// Chạy migration cho toàn bộ database (TenantDb + LaundryDb).
        /// Yêu cầu header X-Admin-Key khớp với cấu hình AdminKey trong appsettings.
        /// </summary>
        [HttpPost("migrate")]
        public async Task<IActionResult> Migrate([FromHeader(Name = "X-Admin-Key")] string? adminKey)
        {
            var expectedKey = _configuration["AdminKey"];
            if (!string.IsNullOrEmpty(expectedKey) && adminKey != expectedKey)
                return Unauthorized(new { message = "Thiếu hoặc sai X-Admin-Key." });

            var result = new MigrateResult();

            try
            {
                var tenantPending = await _tenantDb.Database.GetPendingMigrationsAsync();
                await _tenantDb.Database.MigrateAsync();
                result.TenantDb = new DbMigrateDetail
                {
                    Applied = tenantPending.ToList(),
                    Message = "OK"
                };
            }
            catch (Exception ex)
            {
                result.TenantDb = new DbMigrateDetail { Message = $"Lỗi: {ex.Message}" };
                result.Success = false;
            }

            try
            {
                var laundryPending = await _laundryDb.Database.GetPendingMigrationsAsync();
                await _laundryDb.Database.MigrateAsync();
                result.LaundryDb = new DbMigrateDetail
                {
                    Applied = laundryPending.ToList(),
                    Message = "OK"
                };
            }
            catch (Exception ex)
            {
                result.LaundryDb = new DbMigrateDetail { Message = $"Lỗi: {ex.Message}" };
                result.Success = false;
            }

            return result.Success ? Ok(result) : StatusCode(500, result);
        }

        /// <summary>
        /// Kiểm tra các migration chưa được áp dụng mà không chạy migrate.
        /// </summary>
        [HttpGet("pending-migrations")]
        public async Task<IActionResult> PendingMigrations([FromHeader(Name = "X-Admin-Key")] string? adminKey)
        {
            var expectedKey = _configuration["AdminKey"];
            if (!string.IsNullOrEmpty(expectedKey) && adminKey != expectedKey)
                return Unauthorized(new { message = "Thiếu hoặc sai X-Admin-Key." });

            var tenantPending = await _tenantDb.Database.GetPendingMigrationsAsync();
            var laundryPending = await _laundryDb.Database.GetPendingMigrationsAsync();

            return Ok(new
            {
                tenantDb = tenantPending,
                laundryDb = laundryPending
            });
        }

        private class MigrateResult
        {
            public bool Success { get; set; } = true;
            public DbMigrateDetail TenantDb { get; set; } = new();
            public DbMigrateDetail LaundryDb { get; set; } = new();
        }

        private class DbMigrateDetail
        {
            public string Message { get; set; } = string.Empty;
            public List<string> Applied { get; set; } = new();
        }
    }
}
