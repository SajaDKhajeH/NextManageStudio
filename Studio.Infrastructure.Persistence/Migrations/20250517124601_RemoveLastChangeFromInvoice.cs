using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLastChangeFromInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_InvoiceChange_LastChangeId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "LastChangeId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChange_InvoiceId",
                schema: "base",
                table: "InvoiceChange",
                column: "InvoiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceChange_Invoice_InvoiceId",
                schema: "base",
                table: "InvoiceChange",
                column: "InvoiceId",
                principalSchema: "base",
                principalTable: "Invoice",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceChange_Invoice_InvoiceId",
                schema: "base",
                table: "InvoiceChange");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceChange_InvoiceId",
                schema: "base",
                table: "InvoiceChange");

            migrationBuilder.AddColumn<long>(
                name: "LastChangeId",
                schema: "base",
                table: "Invoice",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice",
                column: "LastChangeId",
                unique: true,
                filter: "[LastChangeId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_InvoiceChange_LastChangeId",
                schema: "base",
                table: "Invoice",
                column: "LastChangeId",
                principalSchema: "base",
                principalTable: "InvoiceChange",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
