using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectAppointmentNotificationOperation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OperationId",
                schema: "base",
                table: "NotificationSchedule",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                columns: new[] { "TenantId", "OperationId", "EntityName", "EntityId", "TemplateId" },
                unique: true,
                filter: "[OperationId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "OperationId",
                schema: "base",
                table: "NotificationSchedule");
        }
    }
}
