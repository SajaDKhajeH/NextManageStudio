using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CancelableNotificationSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Canceled",
                schema: "base",
                table: "NotificationSchedule",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "CanceledById",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CanceledTime",
                schema: "base",
                table: "NotificationSchedule",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_CanceledById",
                schema: "base",
                table: "NotificationSchedule",
                column: "CanceledById");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationSchedule_Person_CanceledById",
                schema: "base",
                table: "NotificationSchedule",
                column: "CanceledById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NotificationSchedule_Person_CanceledById",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_CanceledById",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "Canceled",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "CanceledById",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "CanceledTime",
                schema: "base",
                table: "NotificationSchedule");
        }
    }
}
