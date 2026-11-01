using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyReportTaskFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // All columns already exist in the database from out-of-band changes.
            // This migration is a no-op; its only purpose is to record the applied state.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CompletionPercentage", table: "DailyReportTasks");
            migrationBuilder.DropColumn(name: "TaskName",             table: "DailyReportTasks");
            migrationBuilder.DropColumn(name: "AdminComment",         table: "DailyReports");
            migrationBuilder.DropColumn(name: "AdminCommentedAt",     table: "DailyReports");
            migrationBuilder.DropColumn(name: "AttachmentPath",       table: "DailyReports");
            migrationBuilder.DropColumn(name: "AttachmentFileName",   table: "DailyReports");
        }
    }
}
