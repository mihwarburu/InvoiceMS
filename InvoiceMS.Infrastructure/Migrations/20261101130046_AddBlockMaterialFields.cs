using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBlockMaterialFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // All columns and indexes already exist in the database from out-of-band changes.
            // This migration is a no-op; its only purpose is to record the applied state.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Customers_BuyFromCustomerId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Customers_SellToCustomerId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_BuyFromCustomerId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_SellToCustomerId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "BuyFromCustomerId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "BuyPrice",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "SalePrice",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "SellToCustomerId",
                table: "Invoices");
        }
    }
}
