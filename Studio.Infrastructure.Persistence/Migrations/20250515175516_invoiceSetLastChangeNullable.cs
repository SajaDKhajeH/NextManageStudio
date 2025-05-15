using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class invoiceSetLastChangeNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.AlterColumn<long>(
                name: "LastChangeId",
                schema: "base",
                table: "Invoice",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 9,
                column: "Name",
                value: "تحویل به مشتری");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice",
                column: "LastChangeId",
                unique: true,
                filter: "[LastChangeId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.AlterColumn<long>(
                name: "LastChangeId",
                schema: "base",
                table: "Invoice",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 9,
                column: "Name",
                value: "تحویل به مشتری ");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice",
                column: "LastChangeId",
                unique: true);
        }
    }
}
