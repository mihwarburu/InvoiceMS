using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPartyToJournalLine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PartyId",
                table: "JournalEntryLines",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "PartyName",
                table: "JournalEntryLines",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "PartyType",
                table: "JournalEntryLines",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PartyId",
                table: "JournalEntryLines");

            migrationBuilder.DropColumn(
                name: "PartyName",
                table: "JournalEntryLines");

            migrationBuilder.DropColumn(
                name: "PartyType",
                table: "JournalEntryLines");
        }
    }
}
