using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContractInvoiceTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InvoicePlacement",
                schema: "base",
                table: "ContractTemplateVersions",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ColumnsJson",
                schema: "base",
                table: "ContractTemplateFields",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowTotals",
                schema: "base",
                table: "ContractTemplateFields",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InvoicePlacement",
                schema: "base",
                table: "ContractTemplateVersions");

            migrationBuilder.DropColumn(
                name: "ColumnsJson",
                schema: "base",
                table: "ContractTemplateFields");

            migrationBuilder.DropColumn(
                name: "ShowTotals",
                schema: "base",
                table: "ContractTemplateFields");
        }
    }
}
