using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DailyReportUserBased : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop the existing NOT NULL FK constraint
            migrationBuilder.DropForeignKey(
                name: "FK_DailyReports_Employees_EmployeeId",
                table: "DailyReports");

            // Add new columns
            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "DailyReports",
                type: "varchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "UserDisplayName",
                table: "DailyReports",
                type: "varchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            // Make EmployeeId nullable
            migrationBuilder.AlterColumn<Guid>(
                name: "EmployeeId",
                table: "DailyReports",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci",
                oldClrType: typeof(Guid),
                oldType: "char(36)",
                oldNullable: false,
                oldCollation: "ascii_general_ci");

            // Add index on UserId for fast per-user queries
            migrationBuilder.CreateIndex(
                name: "IX_DailyReports_UserId",
                table: "DailyReports",
                column: "UserId");

            // Backfill UserId from the linked Employee record (for existing data)
            migrationBuilder.Sql(@"
                UPDATE DailyReports dr
                INNER JOIN Employees e ON dr.EmployeeId = e.Id
                SET dr.UserId = e.UserId, dr.UserDisplayName = e.Name
                WHERE e.UserId IS NOT NULL AND e.UserId != '';
            ");

            // Restore FK as optional (SET NULL on delete)
            migrationBuilder.AddForeignKey(
                name: "FK_DailyReports_Employees_EmployeeId",
                table: "DailyReports",
                column: "EmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyReports_Employees_EmployeeId",
                table: "DailyReports");

            migrationBuilder.DropIndex(
                name: "IX_DailyReports_UserId",
                table: "DailyReports");

            migrationBuilder.DropColumn(name: "UserId", table: "DailyReports");
            migrationBuilder.DropColumn(name: "UserDisplayName", table: "DailyReports");

            migrationBuilder.AlterColumn<Guid>(
                name: "EmployeeId",
                table: "DailyReports",
                type: "char(36)",
                nullable: false,
                collation: "ascii_general_ci",
                oldClrType: typeof(Guid),
                oldType: "char(36)",
                oldNullable: true,
                oldCollation: "ascii_general_ci");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyReports_Employees_EmployeeId",
                table: "DailyReports",
                column: "EmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
