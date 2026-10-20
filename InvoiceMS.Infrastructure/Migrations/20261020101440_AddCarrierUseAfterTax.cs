using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCarrierUseAfterTax : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UseAfterTax",
                table: "Carriers",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UseAfterTax",
                table: "Carriers");
        }
    }
}
