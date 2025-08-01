using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class designerStep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Color",
                schema: "base",
                table: "Item",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true,
                defaultValue: "#808080");

            migrationBuilder.AddColumn<Guid>(
                name: "PreStepNotificationTemplateId",
                schema: "base",
                table: "Item",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[,]
                {
                    { (short)120, false, "مراحل آماده سازی عکس" },
                    { (short)130, false, "مراحل آماده سازی فیلم" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Item_PreStepNotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "PreStepNotificationTemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_NotificationTemplate_PreStepNotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "PreStepNotificationTemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Item_NotificationTemplate_PreStepNotificationTemplateId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropIndex(
                name: "IX_Item_PreStepNotificationTemplateId",
                schema: "base",
                table: "Item");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)120);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)130);

            migrationBuilder.DropColumn(
                name: "Color",
                schema: "base",
                table: "Item");

            migrationBuilder.DropColumn(
                name: "PreStepNotificationTemplateId",
                schema: "base",
                table: "Item");
        }
    }
}
