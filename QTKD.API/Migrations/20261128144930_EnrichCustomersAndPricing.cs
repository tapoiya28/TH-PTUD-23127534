using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QTKD.API.Migrations
{
    /// <inheritdoc />
    public partial class EnrichCustomersAndPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "PriceLists",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "PriceLists",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpirationDate",
                table: "PriceLists",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "PriceItems",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceName",
                table: "PriceItems",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "PriceItems",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Customers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Customers",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxCode",
                table: "Customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Customers",
                keyColumn: "Id",
                keyValue: -2,
                columns: new[] { "Address", "Email", "Phone", "TaxCode" },
                values: new object[] { "Hà Nội", "lienhe@anbinh.example", null, null });

            migrationBuilder.UpdateData(
                table: "Customers",
                keyColumn: "Id",
                keyValue: -1,
                columns: new[] { "Address", "Email", "Phone", "TaxCode" },
                values: new object[] { "TP. Hồ Chí Minh", "kinhdoanh@minhphat.example", null, null });

            migrationBuilder.UpdateData(
                table: "PriceItems",
                keyColumns: new[] { "PriceListId", "ServiceCode" },
                keyValues: new object[] { -1, "DV-001" },
                columns: new[] { "Description", "ServiceName", "Unit" },
                values: new object[] { "Vận chuyển hàng trong phạm vi nội thành.", "Vận chuyển nội thành", "chuyến" });

            migrationBuilder.UpdateData(
                table: "PriceItems",
                keyColumns: new[] { "PriceListId", "ServiceCode" },
                keyValues: new object[] { -1, "DV-002" },
                columns: new[] { "Description", "ServiceName", "Unit" },
                values: new object[] { "Lưu kho hàng hóa theo tháng.", "Lưu kho", "tháng" });

            migrationBuilder.UpdateData(
                table: "PriceLists",
                keyColumn: "Id",
                keyValue: -1,
                columns: new[] { "Currency", "Description", "ExpirationDate" },
                values: new object[] { "VND", "Bảng giá mẫu cho dịch vụ vận chuyển và lưu kho.", new DateOnly(2026, 12, 31) });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PriceLists_Currency",
                table: "PriceLists",
                sql: "\"Currency\" IS NULL OR \"Currency\" ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PriceLists_DateRange",
                table: "PriceLists",
                sql: "\"ExpirationDate\" IS NULL OR \"ExpirationDate\" >= \"EffectiveDate\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PriceLists_Currency",
                table: "PriceLists");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PriceLists_DateRange",
                table: "PriceLists");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "PriceLists");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "PriceLists");

            migrationBuilder.DropColumn(
                name: "ExpirationDate",
                table: "PriceLists");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "PriceItems");

            migrationBuilder.DropColumn(
                name: "ServiceName",
                table: "PriceItems");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "PriceItems");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "TaxCode",
                table: "Customers");
        }
    }
}
