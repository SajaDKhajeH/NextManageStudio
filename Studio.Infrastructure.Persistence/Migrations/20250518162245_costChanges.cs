using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class costChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RefNumber",
                schema: "base",
                table: "Cost",
                newName: "TrackingCode");

            migrationBuilder.RenameColumn(
                name: "PaidType",
                schema: "base",
                table: "Cost",
                newName: "PayTypeId");

            migrationBuilder.RenameColumn(
                name: "PaidTo",
                schema: "base",
                table: "Cost",
                newName: "PayToId");

            migrationBuilder.RenameColumn(
                name: "PaidFrom",
                schema: "base",
                table: "Cost",
                newName: "PayFromId");

            migrationBuilder.RenameColumn(
                name: "CostType",
                schema: "base",
                table: "Cost",
                newName: "ExpenseTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_ExpenseTypeId",
                schema: "base",
                table: "Cost",
                column: "ExpenseTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayFromId",
                schema: "base",
                table: "Cost",
                column: "PayFromId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayToId",
                schema: "base",
                table: "Cost",
                column: "PayToId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayTypeId",
                schema: "base",
                table: "Cost",
                column: "PayTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Item_ExpenseTypeId",
                schema: "base",
                table: "Cost",
                column: "ExpenseTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Item_PayTypeId",
                schema: "base",
                table: "Cost",
                column: "PayTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Person_PayFromId",
                schema: "base",
                table: "Cost",
                column: "PayFromId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Person_PayToId",
                schema: "base",
                table: "Cost",
                column: "PayToId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Item_ExpenseTypeId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Item_PayTypeId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Person_PayFromId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Person_PayToId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_ExpenseTypeId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_PayFromId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_PayToId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_PayTypeId",
                schema: "base",
                table: "Cost");

            migrationBuilder.RenameColumn(
                name: "TrackingCode",
                schema: "base",
                table: "Cost",
                newName: "RefNumber");

            migrationBuilder.RenameColumn(
                name: "PayTypeId",
                schema: "base",
                table: "Cost",
                newName: "PaidType");

            migrationBuilder.RenameColumn(
                name: "PayToId",
                schema: "base",
                table: "Cost",
                newName: "PaidTo");

            migrationBuilder.RenameColumn(
                name: "PayFromId",
                schema: "base",
                table: "Cost",
                newName: "PaidFrom");

            migrationBuilder.RenameColumn(
                name: "ExpenseTypeId",
                schema: "base",
                table: "Cost",
                newName: "CostType");
        }
    }
}
