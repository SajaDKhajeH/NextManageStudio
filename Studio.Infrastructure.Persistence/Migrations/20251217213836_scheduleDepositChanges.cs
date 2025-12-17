using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class scheduleDepositChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "OnlinePaymentId",
                schema: "base",
                table: "Transaction",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TypeEntityId",
                schema: "base",
                table: "ShortUrl",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceUnit",
                schema: "base",
                table: "OnlinePayment",
                type: "char(3)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OnlinePaymentId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "TypeEntityId",
                schema: "base",
                table: "ShortUrl");

            migrationBuilder.DropColumn(
                name: "PriceUnit",
                schema: "base",
                table: "OnlinePayment");
        }
    }
}
