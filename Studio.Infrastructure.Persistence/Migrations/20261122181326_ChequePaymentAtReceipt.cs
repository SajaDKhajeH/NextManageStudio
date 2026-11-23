using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChequePaymentAtReceipt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheque_Transaction_ClearedTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.DropIndex(
                name: "UX_Cheque_ClearedTransactionId",
                schema: "base",
                table: "Cheque");

            // The payment a cleared cheque used to link is exactly the cheque's payment now (recorded at receipt): rename,
            // never reinterpret as a reversal. Schema only — no data is moved or backfilled.
            migrationBuilder.RenameColumn(
                name: "ClearedTransactionId",
                schema: "base",
                table: "Cheque",
                newName: "PaymentTransactionId");

            migrationBuilder.AddColumn<long>(
                name: "ReversalTransactionId",
                schema: "base",
                table: "Cheque",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Cheque_PaymentTransactionId",
                schema: "base",
                table: "Cheque",
                column: "PaymentTransactionId",
                unique: true,
                filter: "[PaymentTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Cheque_ReversalTransactionId",
                schema: "base",
                table: "Cheque",
                column: "ReversalTransactionId",
                unique: true,
                filter: "[ReversalTransactionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Cheque_Transaction_PaymentTransactionId",
                schema: "base",
                table: "Cheque",
                column: "PaymentTransactionId",
                principalSchema: "base",
                principalTable: "Transaction",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Cheque_Transaction_ReversalTransactionId",
                schema: "base",
                table: "Cheque",
                column: "ReversalTransactionId",
                principalSchema: "base",
                principalTable: "Transaction",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheque_Transaction_PaymentTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.DropForeignKey(
                name: "FK_Cheque_Transaction_ReversalTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.DropIndex(
                name: "UX_Cheque_PaymentTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.DropIndex(
                name: "UX_Cheque_ReversalTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.DropColumn(
                name: "ReversalTransactionId",
                schema: "base",
                table: "Cheque");

            migrationBuilder.RenameColumn(
                name: "PaymentTransactionId",
                schema: "base",
                table: "Cheque",
                newName: "ClearedTransactionId");

            migrationBuilder.CreateIndex(
                name: "UX_Cheque_ClearedTransactionId",
                schema: "base",
                table: "Cheque",
                column: "ClearedTransactionId",
                unique: true,
                filter: "[ClearedTransactionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Cheque_Transaction_ClearedTransactionId",
                schema: "base",
                table: "Cheque",
                column: "ClearedTransactionId",
                principalSchema: "base",
                principalTable: "Transaction",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
