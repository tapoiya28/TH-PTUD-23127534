using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QTKD.API.Migrations
{
    /// <inheritdoc />
    public partial class AddContractDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Contracts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Contracts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "Contracts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalValue",
                table: "Contracts",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Contracts",
                keyColumn: "Id",
                keyValue: -1,
                columns: new[] { "Currency", "Description", "Title", "TotalValue" },
                values: new object[] { null, "Hợp đồng mẫu phục vụ kịch bản lập nháp và gửi trình duyệt.", "Hợp đồng dịch vụ Minh Phát", null });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Contracts_ValueAndCurrency",
                table: "Contracts",
                sql: "(\"TotalValue\" IS NULL AND \"Currency\" IS NULL) OR\n(\"TotalValue\" IS NOT NULL AND \"TotalValue\" >= 0\n AND \"Currency\" IS NOT NULL AND \"Currency\" ~ '^[A-Z]{3}$')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Contracts_ValueAndCurrency",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "TotalValue",
                table: "Contracts");
        }
    }
}
