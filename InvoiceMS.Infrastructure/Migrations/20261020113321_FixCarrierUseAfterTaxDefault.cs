using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixCarrierUseAfterTaxDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Restore incl-VAT default: the previous migration incorrectly defaulted to false.
            // All carriers should use TotalAfterTax unless explicitly set otherwise.
            migrationBuilder.AlterColumn<bool>(
                name: "UseAfterTax",
                table: "Carriers",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "tinyint(1)",
                oldDefaultValue: false);

            migrationBuilder.Sql("UPDATE Carriers SET UseAfterTax = 1 WHERE UseAfterTax = 0;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "UseAfterTax",
                table: "Carriers",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "tinyint(1)",
                oldDefaultValue: true);

            migrationBuilder.Sql("UPDATE Carriers SET UseAfterTax = 0 WHERE UseAfterTax = 1;");
        }
    }
}
