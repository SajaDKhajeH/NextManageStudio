using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class scheduleIdToTransaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ScheduleId",
                schema: "base",
                table: "Transaction",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_ScheduleId",
                schema: "base",
                table: "Transaction",
                column: "ScheduleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_Schedule_ScheduleId",
                schema: "base",
                table: "Transaction",
                column: "ScheduleId",
                principalSchema: "base",
                principalTable: "Schedule",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_Schedule_ScheduleId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropIndex(
                name: "IX_Transaction_ScheduleId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "ScheduleId",
                schema: "base",
                table: "Transaction");
        }
    }
}
