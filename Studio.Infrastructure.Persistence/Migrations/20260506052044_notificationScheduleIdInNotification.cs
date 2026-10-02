using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class notificationScheduleIdInNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "NotificationScheduleId",
                schema: "base",
                table: "Notification",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_NotificationScheduleId",
                schema: "base",
                table: "Notification",
                column: "NotificationScheduleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notification_NotificationSchedule_NotificationScheduleId",
                schema: "base",
                table: "Notification",
                column: "NotificationScheduleId",
                principalSchema: "base",
                principalTable: "NotificationSchedule",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notification_NotificationSchedule_NotificationScheduleId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropIndex(
                name: "IX_Notification_NotificationScheduleId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "NotificationScheduleId",
                schema: "base",
                table: "Notification");
        }
    }
}
