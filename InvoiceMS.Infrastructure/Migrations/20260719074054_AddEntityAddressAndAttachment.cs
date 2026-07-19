using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEntityAddressAndAttachment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Customers
            migrationBuilder.AddColumn<string>(name: "TaxNumber",        table: "Customers", type: "varchar(15)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressCountry",   table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressState",     table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressDistrict",  table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressStreet",    table: "Customers", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressPostalCode",table: "Customers", type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingCountry",  table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingState",    table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingDistrict", table: "Customers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingStreet",   table: "Customers", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingPostalCode",table:"Customers", type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AttachmentPath",   table: "Customers", type: "varchar(500)", nullable: false, defaultValue: "");

            // Vendors
            migrationBuilder.AddColumn<string>(name: "TaxNumber",        table: "Vendors", type: "varchar(15)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressCountry",   table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressState",     table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressDistrict",  table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressStreet",    table: "Vendors", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressPostalCode",table: "Vendors", type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingCountry",  table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingState",    table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingDistrict", table: "Vendors", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingStreet",   table: "Vendors", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingPostalCode",table:"Vendors",  type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AttachmentPath",   table: "Vendors", type: "varchar(500)", nullable: false, defaultValue: "");

            // Carriers
            migrationBuilder.AddColumn<string>(name: "TaxNumber",        table: "Carriers", type: "varchar(15)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressCountry",   table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressState",     table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressDistrict",  table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressStreet",    table: "Carriers", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AddressPostalCode",table: "Carriers", type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingCountry",  table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingState",    table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingDistrict", table: "Carriers", type: "varchar(100)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingStreet",   table: "Carriers", type: "varchar(200)", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "ShippingPostalCode",table:"Carriers",  type: "varchar(20)",  nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "AttachmentPath",   table: "Carriers", type: "varchar(500)", nullable: false, defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "Customers", "Vendors", "Carriers" })
            {
                migrationBuilder.DropColumn(name: "TaxNumber",         table: table);
                migrationBuilder.DropColumn(name: "AddressCountry",    table: table);
                migrationBuilder.DropColumn(name: "AddressState",      table: table);
                migrationBuilder.DropColumn(name: "AddressDistrict",   table: table);
                migrationBuilder.DropColumn(name: "AddressStreet",     table: table);
                migrationBuilder.DropColumn(name: "AddressPostalCode", table: table);
                migrationBuilder.DropColumn(name: "ShippingCountry",   table: table);
                migrationBuilder.DropColumn(name: "ShippingState",     table: table);
                migrationBuilder.DropColumn(name: "ShippingDistrict",  table: table);
                migrationBuilder.DropColumn(name: "ShippingStreet",    table: table);
                migrationBuilder.DropColumn(name: "ShippingPostalCode",table: table);
                migrationBuilder.DropColumn(name: "AttachmentPath",    table: table);
            }
        }
    }
}
