using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCarrierVendorId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VendorId",
                table: "Carriers",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_Carriers_VendorId",
                table: "Carriers",
                column: "VendorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Carriers_Vendors_VendorId",
                table: "Carriers",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Carriers_Vendors_VendorId",
                table: "Carriers");

            migrationBuilder.DropIndex(
                name: "IX_Carriers_VendorId",
                table: "Carriers");

            migrationBuilder.DropColumn(
                name: "VendorId",
                table: "Carriers");
        }
    }
}
