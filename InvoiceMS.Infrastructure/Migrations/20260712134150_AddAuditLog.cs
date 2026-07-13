using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Revert the accidental TEXT change to Vendors.TaxId that was applied before
            // the migration failed on the indexed Name column.
            migrationBuilder.AlterColumn<string>(
                name: "TaxId",
                table: "Vendors",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 50);

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id        = table.Column<Guid>  (type: "char(36)",    nullable: false),
                    UserId    = table.Column<string>(type: "varchar(450)", maxLength: 450, nullable: false),
                    UserEmail = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    UserName  = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    Action    = table.Column<string>(type: "varchar(50)",  maxLength: 50,  nullable: false),
                    EntityType= table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    EntityId  = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    EntityName= table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AuditLogs");

            migrationBuilder.AlterColumn<string>(
                name: "TaxId",
                table: "Vendors",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50);
        }
    }
}
