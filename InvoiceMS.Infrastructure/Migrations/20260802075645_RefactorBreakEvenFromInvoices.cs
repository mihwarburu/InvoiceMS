using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorBreakEvenFromInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BreakEvenDailyEntries");

            migrationBuilder.DropColumn(
                name: "FactoryName",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "ProductType",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "PurchasePrice",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "SellingPrice",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "TransportCost",
                table: "BreakEvenConfigs");

            migrationBuilder.AddColumn<string>(
                name: "MaterialType",
                table: "BreakEvenConfigs",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "VendorId",
                table: "BreakEvenConfigs",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_BreakEvenConfigs_VendorId_MaterialType",
                table: "BreakEvenConfigs",
                columns: new[] { "VendorId", "MaterialType" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BreakEvenConfigs_Vendors_VendorId",
                table: "BreakEvenConfigs",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BreakEvenConfigs_Vendors_VendorId",
                table: "BreakEvenConfigs");

            migrationBuilder.DropIndex(
                name: "IX_BreakEvenConfigs_VendorId_MaterialType",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "MaterialType",
                table: "BreakEvenConfigs");

            migrationBuilder.DropColumn(
                name: "VendorId",
                table: "BreakEvenConfigs");

            migrationBuilder.AddColumn<string>(
                name: "FactoryName",
                table: "BreakEvenConfigs",
                type: "varchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ProductType",
                table: "BreakEvenConfigs",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "PurchasePrice",
                table: "BreakEvenConfigs",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SellingPrice",
                table: "BreakEvenConfigs",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TransportCost",
                table: "BreakEvenConfigs",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "BreakEvenDailyEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ConfigId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ActualTons = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BreakEvenDailyEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BreakEvenDailyEntries_BreakEvenConfigs_ConfigId",
                        column: x => x.ConfigId,
                        principalTable: "BreakEvenConfigs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_BreakEvenDailyEntries_ConfigId_Year_Month_Day",
                table: "BreakEvenDailyEntries",
                columns: new[] { "ConfigId", "Year", "Month", "Day" },
                unique: true);
        }
    }
}
