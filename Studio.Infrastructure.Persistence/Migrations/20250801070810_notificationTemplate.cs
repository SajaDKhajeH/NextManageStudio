using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class notificationTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBaseTemplate",
                schema: "base",
                table: "NotificationTemplate",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Item",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Item_NotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "NotificationTemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "NotificationTemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Item_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropIndex(
                name: "IX_Item_NotificationTemplateId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropColumn(
                name: "IsBaseTemplate",
                schema: "base",
                table: "NotificationTemplate");

            migrationBuilder.DropColumn(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Item");
        }
    }
}
