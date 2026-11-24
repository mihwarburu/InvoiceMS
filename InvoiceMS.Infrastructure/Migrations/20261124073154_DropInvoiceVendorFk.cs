using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropInvoiceVendorFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE `Invoices` DROP FOREIGN KEY `FK_Invoices_Vendors_VendorId`;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE `Invoices` ADD CONSTRAINT `FK_Invoices_Vendors_VendorId` " +
                "FOREIGN KEY (`VendorId`) REFERENCES `Vendors` (`Id`) ON DELETE RESTRICT;");
        }
    }
}
