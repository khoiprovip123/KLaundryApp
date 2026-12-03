using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastucture.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrintDocumentTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    UpdateById = table.Column<string>(type: "text", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintDocumentTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplates_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplates_AspNetUsers_UpdateById",
                        column: x => x.UpdateById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplates_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrintPaperProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WidthMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    HeightMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Orientation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MarginTopMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    MarginRightMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    MarginBottomMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    MarginLeftMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    UpdateById = table.Column<string>(type: "text", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintPaperProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintPaperProfiles_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintPaperProfiles_AspNetUsers_UpdateById",
                        column: x => x.UpdateById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintPaperProfiles_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrintDocumentTemplateVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    CssContent = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PublishedTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    UpdateById = table.Column<string>(type: "text", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintDocumentTemplateVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplateVersions_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplateVersions_AspNetUsers_UpdateById",
                        column: x => x.UpdateById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplateVersions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrintDocumentTemplateVersions_PrintDocumentTemplates_Templa~",
                        column: x => x.TemplateId,
                        principalTable: "PrintDocumentTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrintTemplateAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaperProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    UpdateById = table.Column<string>(type: "text", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintTemplateAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_AspNetUsers_UpdateById",
                        column: x => x.UpdateById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_PrintDocumentTemplateVersions_Temp~",
                        column: x => x.TemplateVersionId,
                        principalTable: "PrintDocumentTemplateVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_PrintDocumentTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "PrintDocumentTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PrintTemplateAssignments_PrintPaperProfiles_PaperProfileId",
                        column: x => x.PaperProfileId,
                        principalTable: "PrintPaperProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplates_Code",
                table: "PrintDocumentTemplates",
                column: "Code",
                unique: true,
                filter: "\"CompanyId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplates_CompanyId_Code",
                table: "PrintDocumentTemplates",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplates_CreatedById",
                table: "PrintDocumentTemplates",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplates_UpdateById",
                table: "PrintDocumentTemplates",
                column: "UpdateById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplateVersions_CompanyId",
                table: "PrintDocumentTemplateVersions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplateVersions_CreatedById",
                table: "PrintDocumentTemplateVersions",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplateVersions_TemplateId_Status",
                table: "PrintDocumentTemplateVersions",
                columns: new[] { "TemplateId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplateVersions_TemplateId_Version",
                table: "PrintDocumentTemplateVersions",
                columns: new[] { "TemplateId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrintDocumentTemplateVersions_UpdateById",
                table: "PrintDocumentTemplateVersions",
                column: "UpdateById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintPaperProfiles_Code",
                table: "PrintPaperProfiles",
                column: "Code",
                unique: true,
                filter: "\"CompanyId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PrintPaperProfiles_CompanyId_Code",
                table: "PrintPaperProfiles",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrintPaperProfiles_CreatedById",
                table: "PrintPaperProfiles",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintPaperProfiles_UpdateById",
                table: "PrintPaperProfiles",
                column: "UpdateById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_CompanyId_TemplateId",
                table: "PrintTemplateAssignments",
                columns: new[] { "CompanyId", "TemplateId" },
                unique: true,
                filter: "\"IsDefault\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_CreatedById",
                table: "PrintTemplateAssignments",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_PaperProfileId",
                table: "PrintTemplateAssignments",
                column: "PaperProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_TemplateId_IsDefault",
                table: "PrintTemplateAssignments",
                columns: new[] { "TemplateId", "IsDefault" });

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_TemplateVersionId",
                table: "PrintTemplateAssignments",
                column: "TemplateVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_PrintTemplateAssignments_UpdateById",
                table: "PrintTemplateAssignments",
                column: "UpdateById");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrintTemplateAssignments");

            migrationBuilder.DropTable(
                name: "PrintDocumentTemplateVersions");

            migrationBuilder.DropTable(
                name: "PrintPaperProfiles");

            migrationBuilder.DropTable(
                name: "PrintDocumentTemplates");
        }
    }
}
