using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class notificationTemplateId_In_Notification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Notification",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TemplateId",
                schema: "base",
                table: "Notification",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_NotificationTemplateId",
                schema: "base",
                table: "Notification",
                column: "NotificationTemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notification_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Notification",
                column: "NotificationTemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notification_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropIndex(
                name: "IX_Notification_NotificationTemplateId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "TemplateId",
                schema: "base",
                table: "Notification");
        }
    }
}
