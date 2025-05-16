using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class invoiceStatusActive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                schema: "base",
                table: "InvoiceStatus",
                newName: "Title");

            migrationBuilder.AddColumn<bool>(
                name: "Active",
                schema: "base",
                table: "InvoiceStatus",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 1,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 2,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 3,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 4,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 5,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 6,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 7,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 8,
                column: "Active",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 9,
                column: "Active",
                value: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Active",
                schema: "base",
                table: "InvoiceStatus");

            migrationBuilder.RenameColumn(
                name: "Title",
                schema: "base",
                table: "InvoiceStatus",
                newName: "Name");
        }
    }
}
