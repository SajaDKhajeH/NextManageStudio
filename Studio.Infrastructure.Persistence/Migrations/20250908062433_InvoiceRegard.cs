using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceRegard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pay_Item_PayTypeId",
                schema: "base",
                table: "Pay");

            migrationBuilder.DropColumn(
                name: "PaidPrice",
                schema: "base",
                table: "Invoice");

            migrationBuilder.AlterColumn<long>(
                name: "PayTypeId",
                schema: "base",
                table: "Pay",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<byte>(
                name: "PayRegard",
                schema: "base",
                table: "Pay",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddForeignKey(
                name: "FK_Pay_Item_PayTypeId",
                schema: "base",
                table: "Pay",
                column: "PayTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pay_Item_PayTypeId",
                schema: "base",
                table: "Pay");

            migrationBuilder.DropColumn(
                name: "PayRegard",
                schema: "base",
                table: "Pay");

            migrationBuilder.AlterColumn<long>(
                name: "PayTypeId",
                schema: "base",
                table: "Pay",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidPrice",
                schema: "base",
                table: "Invoice",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddForeignKey(
                name: "FK_Pay_Item_PayTypeId",
                schema: "base",
                table: "Pay",
                column: "PayTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
