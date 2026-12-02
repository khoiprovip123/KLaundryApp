using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastucture.Migrations
{
    /// <summary>
    /// Hand-written migration (dotnet-ef bản 6 không tương thích EF9).
    /// Dùng CREATE TABLE IF NOT EXISTS để an toàn với DB cũ đã có bảng
    /// được tạo bằng SQL script thủ công trước đây.
    /// </summary>
    [DbContext(typeof(LaundryDbContext))]
    [Migration("20261201090000_AddRefreshTokens")]
    public partial class AddRefreshTokens : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""RefreshTokens"" (
    ""Id"" uuid NOT NULL,
    ""Token"" text NOT NULL,
    ""TokenType"" text NOT NULL,
    ""UserId"" text NOT NULL,
    ""CompanyId"" uuid NULL,
    ""ExpiresAt"" timestamp with time zone NOT NULL,
    ""RevokedAt"" timestamp with time zone NULL,
    ""DateCreated"" timestamp with time zone NOT NULL,
    ""LastUpdated"" timestamp with time zone NOT NULL,
    ""CreatedById"" text NULL,
    ""UpdateById"" text NULL,
    CONSTRAINT ""PK_RefreshTokens"" PRIMARY KEY (""Id"")
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_RefreshTokens_Token"" ON ""RefreshTokens"" (""Token"");
CREATE INDEX IF NOT EXISTS ""IX_RefreshTokens_TokenType"" ON ""RefreshTokens"" (""TokenType"");
CREATE INDEX IF NOT EXISTS ""IX_RefreshTokens_UserId"" ON ""RefreshTokens"" (""UserId"");
CREATE INDEX IF NOT EXISTS ""IX_RefreshTokens_CreatedById"" ON ""RefreshTokens"" (""CreatedById"");
CREATE INDEX IF NOT EXISTS ""IX_RefreshTokens_UpdateById"" ON ""RefreshTokens"" (""UpdateById"");
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS ""RefreshTokens"";");
        }
    }
}
