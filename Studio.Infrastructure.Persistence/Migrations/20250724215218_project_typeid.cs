using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class project_typeid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProjectTypeId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Project_ProjectTypeId",
                schema: "base",
                table: "Project",
                column: "ProjectTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_ProjectTypeId",
                schema: "base",
                table: "Project",
                column: "ProjectTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_ProjectTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_ProjectTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "ProjectTypeId",
                schema: "base",
                table: "Project");
        }
    }
}
