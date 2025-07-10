using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SubItem_For_Item : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_StatusId",
                schema: "base",
                table: "Project");

            migrationBuilder.AddColumn<Guid>(
                name: "ItemId",
                schema: "base",
                table: "Item",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Item_ItemId",
                schema: "base",
                table: "Item",
                column: "ItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item",
                column: "ItemId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_ProjectStatus_StatusId",
                schema: "base",
                table: "Project",
                column: "StatusId",
                principalSchema: "base",
                principalTable: "ProjectStatus",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_ProjectStatus_StatusId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Item_ItemId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropColumn(
                name: "ItemId",
                schema: "base",
                table: "Item");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_StatusId",
                schema: "base",
                table: "Project",
                column: "StatusId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
