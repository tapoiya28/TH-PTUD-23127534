using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QTKD.API.Migrations
{
    /// <inheritdoc />
    public partial class Week06ContractRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Contracts_Submission",
                table: "Contracts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Contracts_Submission",
                table: "Contracts",
                sql: "(\"Status\" IN ('Draft', 'RevisionRequested') AND \"SubmittedAt\" IS NULL) OR\r\n(\"Status\" = 'PendingApproval' AND \"StartDate\" IS NOT NULL\r\n AND \"EndDate\" IS NOT NULL AND \"SubmittedAt\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Contracts_Submission",
                table: "Contracts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Contracts_Submission",
                table: "Contracts",
                sql: "(\"Status\" = 'Draft' AND \"SubmittedAt\" IS NULL) OR\n(\"Status\" = 'PendingApproval' AND \"StartDate\" IS NOT NULL\n AND \"EndDate\" IS NOT NULL AND \"SubmittedAt\" IS NOT NULL)");
        }
    }
}
