using Infrastucture.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastucture.Migrations
{
    /// <summary>
    /// Hand-written data-only migration (dotnet-ef 6 không tương thích EF9).
    /// Backfill CompanyId cho các bảng con trước khi bật global query filter fail-closed,
    /// tránh làm "biến mất" các bản ghi cũ có CompanyId null.
    /// Idempotent: chỉ cập nhật dòng còn null.
    /// </summary>
    [DbContext(typeof(LaundryDbContext))]
    [Migration("20261202090000_BackfillCompanyId")]
    public partial class BackfillCompanyId : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE ""OrderItems"" oi
SET ""CompanyId"" = o.""CompanyId""
FROM ""Orders"" o
WHERE oi.""OrderId"" = o.""Id""
  AND oi.""CompanyId"" IS NULL
  AND o.""CompanyId"" IS NOT NULL;

UPDATE ""PaymentOrder"" po
SET ""CompanyId"" = p.""CompanyId""
FROM ""Payments"" p
WHERE po.""PaymentId"" = p.""Id""
  AND po.""CompanyId"" IS NULL
  AND p.""CompanyId"" IS NOT NULL;

UPDATE ""PaymentOrder"" po
SET ""CompanyId"" = o.""CompanyId""
FROM ""Orders"" o
WHERE po.""OrderId"" = o.""Id""
  AND po.""CompanyId"" IS NULL
  AND o.""CompanyId"" IS NOT NULL;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data-only backfill: không rollback (không thể phân biệt dữ liệu đã backfill).
        }
    }
}
