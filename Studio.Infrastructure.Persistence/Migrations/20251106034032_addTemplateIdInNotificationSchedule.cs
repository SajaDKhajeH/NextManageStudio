using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addTemplateIdInNotificationSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "SendAt",
                schema: "base",
                table: "NotificationSchedule",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)");

            migrationBuilder.AddColumn<long>(
                name: "TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                column: "TemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                column: "TemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SendAt",
                schema: "base",
                table: "NotificationSchedule",
                type: "datetime2(0)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)",
                oldDefaultValueSql: "GETDATE()");
        }
    }
}
