using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBankNameToPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BankName",
                table: "VendorPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BankName",
                table: "CashReceipts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BankName",
                table: "CarrierPayments",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BankName",
                table: "VendorPayments");

            migrationBuilder.DropColumn(
                name: "BankName",
                table: "CashReceipts");

            migrationBuilder.DropColumn(
                name: "BankName",
                table: "CarrierPayments");
        }
    }
}
