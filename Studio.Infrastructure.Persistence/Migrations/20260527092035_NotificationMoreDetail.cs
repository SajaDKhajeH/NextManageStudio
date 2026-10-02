using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificationMoreDetail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ScheduleId",
                schema: "base",
                table: "Notification",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_ScheduleId",
                schema: "base",
                table: "Notification",
                column: "ScheduleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notification_Schedule_ScheduleId",
                schema: "base",
                table: "Notification",
                column: "ScheduleId",
                principalSchema: "base",
                principalTable: "Schedule",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notification_Schedule_ScheduleId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropIndex(
                name: "IX_Notification_ScheduleId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "ScheduleId",
                schema: "base",
                table: "Notification");
        }
    }
}
