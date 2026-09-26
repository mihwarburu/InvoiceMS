using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveLocationToEquipmentCardDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentCards_Locations_LocationId",
                table: "EquipmentCards");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentCards_LocationId",
                table: "EquipmentCards");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "EquipmentCards");

            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                table: "EquipmentCardDays",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentCardDays_LocationId",
                table: "EquipmentCardDays",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentCardDays_Locations_LocationId",
                table: "EquipmentCardDays",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentCardDays_Locations_LocationId",
                table: "EquipmentCardDays");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentCardDays_LocationId",
                table: "EquipmentCardDays");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "EquipmentCardDays");

            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                table: "EquipmentCards",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentCards_LocationId",
                table: "EquipmentCards",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentCards_Locations_LocationId",
                table: "EquipmentCards",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
