using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TransactionOnlinePaymentUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // APP-301 guard: the index cannot be created while a payment is credited twice (the bug this fixes) or a
            // ledger row points at a missing payment. Resolve those first with
            // Studio.Infrastructure.Persistence/Scripts/Repairs/APP-301_DuplicateOnlinePaymentCredits.sql.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT OnlinePaymentId FROM base.[Transaction]
                           WHERE OnlinePaymentId IS NOT NULL GROUP BY OnlinePaymentId HAVING COUNT(*) > 1)
                    THROW 50002, 'APP-301: some online payments are credited more than once. Run Scripts/Repairs/APP-301_DuplicateOnlinePaymentCredits.sql, resolve the duplicates, then re-run the migration.', 1;

                IF EXISTS (SELECT 1 FROM base.[Transaction] AS t
                           WHERE t.OnlinePaymentId IS NOT NULL
                             AND NOT EXISTS (SELECT 1 FROM base.OnlinePayment AS op WHERE op.Id = t.OnlinePaymentId))
                    THROW 50003, 'APP-301: ledger rows reference missing online payments. Run Scripts/Repairs/APP-301_DuplicateOnlinePaymentCredits.sql (section 2) and fix them first.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "UX_Transaction_OnlinePaymentId",
                schema: "base",
                table: "Transaction",
                column: "OnlinePaymentId",
                unique: true,
                filter: "[OnlinePaymentId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_OnlinePayment_OnlinePaymentId",
                schema: "base",
                table: "Transaction",
                column: "OnlinePaymentId",
                principalSchema: "base",
                principalTable: "OnlinePayment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_OnlinePayment_OnlinePaymentId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropIndex(
                name: "UX_Transaction_OnlinePaymentId",
                schema: "base",
                table: "Transaction");
        }
    }
}
