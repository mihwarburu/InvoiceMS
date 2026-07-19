using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixVendorColumnTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fix columns that were corrupted to TEXT by a failed AlterColumn operation.
            migrationBuilder.Sql("ALTER TABLE `Vendors` MODIFY COLUMN `TaxId` varchar(50) CHARACTER SET utf8mb4 NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE `Vendors` MODIFY COLUMN `OpeningBalance` decimal(18,2) NOT NULL DEFAULT 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE `Vendors` MODIFY COLUMN `TaxId` text CHARACTER SET utf8mb4 NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `Vendors` MODIFY COLUMN `OpeningBalance` longtext CHARACTER SET utf8mb4 NOT NULL;");
        }
    }
}
