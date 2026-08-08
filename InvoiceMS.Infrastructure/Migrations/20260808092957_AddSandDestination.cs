using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSandDestination : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DestinationId",
                table: "Invoices",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateTable(
                name: "SandDestinations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SandDestinations", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_DestinationId",
                table: "Invoices",
                column: "DestinationId");

            migrationBuilder.CreateIndex(
                name: "IX_SandDestinations_Name",
                table: "SandDestinations",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_SandDestinations_DestinationId",
                table: "Invoices",
                column: "DestinationId",
                principalTable: "SandDestinations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_SandDestinations_DestinationId",
                table: "Invoices");

            migrationBuilder.DropTable(
                name: "SandDestinations");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_DestinationId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "DestinationId",
                table: "Invoices");
        }
    }
}
