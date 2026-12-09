using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastucture.Migrations
{
    /// <inheritdoc />
    public partial class ServiceCategoryCrud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceCategory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    UpdateById = table.Column<string>(type: "text", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceCategory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceCategory_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceCategory_AspNetUsers_UpdateById",
                        column: x => x.UpdateById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceCategory_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCategory_CompanyId",
                table: "ServiceCategory",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCategory_CreatedById",
                table: "ServiceCategory",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCategory_UpdateById",
                table: "ServiceCategory",
                column: "UpdateById");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "Service",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Service_ServiceCategory_CategoryId",
                table: "Service",
                column: "CategoryId",
                principalTable: "ServiceCategory",
                principalColumn: "Id");

            // Seed loại mặc định cho mỗi cửa hàng đang có dịch vụ, rồi map giá trị cũ
            // (wash/dry/iron/other) sang ServiceCategoryId. Chạy trước khi drop cột Category.
            migrationBuilder.Sql("""
                -- 1. Tạo 4 loại mặc định cho mỗi cửa hàng có dịch vụ
                INSERT INTO "ServiceCategory" ("Id", "Name", "CompanyId", "Active", "DateCreated", "LastUpdated")
                SELECT gen_random_uuid(), t."Name", d."CompanyId", true, now(), now()
                FROM (SELECT DISTINCT "CompanyId" FROM "Service" WHERE "CompanyId" IS NOT NULL) d
                CROSS JOIN (VALUES ('Giặt'), ('Sấy'), ('Hấp ủi'), ('Khác')) AS t("Name");

                -- 2. Map Service.Category cũ sang CategoryId theo cửa hàng
                UPDATE "Service" s
                SET "CategoryId" = sc."Id"
                FROM "ServiceCategory" sc
                WHERE sc."CompanyId" = s."CompanyId"
                  AND sc."Name" = CASE s."Category"
                      WHEN 'wash' THEN 'Giặt'
                      WHEN 'dry'  THEN 'Sấy'
                      WHEN 'iron' THEN 'Hấp ủi'
                      ELSE 'Khác' END;
                """);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Service");

            migrationBuilder.CreateIndex(
                name: "IX_Service_CategoryId",
                table: "Service",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Service_ServiceCategory_CategoryId",
                table: "Service");

            migrationBuilder.DropTable(
                name: "ServiceCategory");

            migrationBuilder.DropIndex(
                name: "IX_Service_CategoryId",
                table: "Service");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Service");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Service",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "other");
        }
    }
}
