using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastucture.Migrations
{
    /// <inheritdoc />
    public partial class addindex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Service_CompanyId",
                table: "Service");

            migrationBuilder.DropIndex(
                name: "IX_Payments_CompanyId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentOrder_CompanyId_DateCreated",
                table: "PaymentOrder");

            migrationBuilder.DropIndex(
                name: "IX_Partners_CompanyId",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CompanyId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_CompanyId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_IRSequences_CompanyId",
                table: "IRSequences");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Orders",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "IRSequences",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Service_CompanyId_Active",
                table: "Service",
                columns: new[] { "CompanyId", "Active" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CompanyId_DateCreated",
                table: "Payments",
                columns: new[] { "CompanyId", "DateCreated" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentOrder_CompanyId_DateCreated",
                table: "PaymentOrder",
                columns: new[] { "CompanyId", "DateCreated" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Partners_CompanyId_Phone",
                table: "Partners",
                columns: new[] { "CompanyId", "Phone" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CompanyId_DateCreated",
                table: "Orders",
                columns: new[] { "CompanyId", "DateCreated" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                table: "Orders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_CompanyId_DateCreated",
                table: "OrderItems",
                columns: new[] { "CompanyId", "DateCreated" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_IRSequences_CompanyId_Code",
                table: "IRSequences",
                columns: new[] { "CompanyId", "Code" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Service_CompanyId_Active",
                table: "Service");

            migrationBuilder.DropIndex(
                name: "IX_Payments_CompanyId_DateCreated",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentOrder_CompanyId_DateCreated",
                table: "PaymentOrder");

            migrationBuilder.DropIndex(
                name: "IX_Partners_CompanyId_Phone",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CompanyId_DateCreated",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_CompanyId_DateCreated",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_IRSequences_CompanyId_Code",
                table: "IRSequences");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "IRSequences",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_Service_CompanyId",
                table: "Service",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CompanyId",
                table: "Payments",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentOrder_CompanyId_DateCreated",
                table: "PaymentOrder",
                columns: new[] { "CompanyId", "DateCreated" });

            migrationBuilder.CreateIndex(
                name: "IX_Partners_CompanyId",
                table: "Partners",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CompanyId",
                table: "Orders",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_CompanyId",
                table: "OrderItems",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_IRSequences_CompanyId",
                table: "IRSequences",
                column: "CompanyId");
        }
    }
}
