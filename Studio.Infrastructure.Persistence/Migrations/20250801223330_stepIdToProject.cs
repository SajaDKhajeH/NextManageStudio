using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class stepIdToProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StepId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_StepId",
                schema: "base",
                table: "Project",
                column: "StepId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_StepId",
                schema: "base",
                table: "Project",
                column: "StepId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_StepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_StepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "StepId",
                schema: "base",
                table: "Project");
        }
    }
}
