using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HallIdInsteadOfLocaltionIdInSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "HallId",
                schema: "base",
                table: "Schedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[] { (short)65, false, "سالن عکاسی" });

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_HallId",
                schema: "base",
                table: "Schedule",
                column: "HallId");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_HallId",
                schema: "base",
                table: "Schedule",
                column: "HallId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_HallId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_HallId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)65);

            migrationBuilder.DropColumn(
                name: "HallId",
                schema: "base",
                table: "Schedule");
        }
    }
}
