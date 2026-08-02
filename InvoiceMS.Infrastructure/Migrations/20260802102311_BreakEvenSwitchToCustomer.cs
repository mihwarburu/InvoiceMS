using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BreakEvenSwitchToCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop old FK if it still exists
            migrationBuilder.Sql(@"
                SET @fkExists = (
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'BreakEvenConfigs'
                      AND CONSTRAINT_NAME = 'FK_BreakEvenConfigs_Vendors_VendorId'
                      AND CONSTRAINT_TYPE = 'FOREIGN KEY'
                );
                SET @sql = IF(@fkExists > 0,
                    'ALTER TABLE `BreakEvenConfigs` DROP FOREIGN KEY `FK_BreakEvenConfigs_Vendors_VendorId`',
                    'SELECT 1'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");

            // Rename column from VendorId → CustomerId with correct collation,
            // or just fix collation if already renamed
            migrationBuilder.Sql(@"
                SET @hasVendorId = (
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME   = 'BreakEvenConfigs'
                      AND COLUMN_NAME  = 'VendorId'
                );
                SET @sql = IF(@hasVendorId > 0,
                    'ALTER TABLE `BreakEvenConfigs` CHANGE `VendorId` `CustomerId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL',
                    'ALTER TABLE `BreakEvenConfigs` MODIFY COLUMN `CustomerId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");

            // Rename index if old name still exists
            migrationBuilder.Sql(@"
                SET @oldIdx = (
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME   = 'BreakEvenConfigs'
                      AND INDEX_NAME   = 'IX_BreakEvenConfigs_VendorId_MaterialType'
                );
                SET @sql = IF(@oldIdx > 0,
                    'ALTER TABLE `BreakEvenConfigs` RENAME INDEX `IX_BreakEvenConfigs_VendorId_MaterialType` TO `IX_BreakEvenConfigs_CustomerId_MaterialType`',
                    'SELECT 1'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");

            // Clear any rows with invalid (old vendor) IDs before adding FK
            migrationBuilder.Sql("DELETE FROM `BreakEvenConfigs` WHERE `CustomerId` NOT IN (SELECT `Id` FROM `Customers`);");

            // Add new FK (drop first if it already exists from a partial run)
            migrationBuilder.Sql(@"
                SET @newFk = (
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME   = 'BreakEvenConfigs'
                      AND CONSTRAINT_NAME = 'FK_BreakEvenConfigs_Customers_CustomerId'
                      AND CONSTRAINT_TYPE = 'FOREIGN KEY'
                );
                SET @sql = IF(@newFk > 0, 'SELECT 1',
                    'ALTER TABLE `BreakEvenConfigs` ADD CONSTRAINT `FK_BreakEvenConfigs_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `Customers` (`Id`) ON DELETE RESTRICT'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BreakEvenConfigs_Customers_CustomerId",
                table: "BreakEvenConfigs");

            migrationBuilder.Sql(@"
                ALTER TABLE `BreakEvenConfigs`
                CHANGE `CustomerId` `VendorId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL;
            ");

            migrationBuilder.Sql(@"
                ALTER TABLE `BreakEvenConfigs`
                RENAME INDEX `IX_BreakEvenConfigs_CustomerId_MaterialType`
                TO `IX_BreakEvenConfigs_VendorId_MaterialType`;
            ");

            migrationBuilder.AddForeignKey(
                name: "FK_BreakEvenConfigs_Vendors_VendorId",
                table: "BreakEvenConfigs",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
