using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectFailed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FailedDesc",
                schema: "base",
                table: "Project",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FailedReasonId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFailed",
                schema: "base",
                table: "Project",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Project_FailedReasonId",
                schema: "base",
                table: "Project",
                column: "FailedReasonId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_FailedReasonId",
                schema: "base",
                table: "Project",
                column: "FailedReasonId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_FailedReasonId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_FailedReasonId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "FailedDesc",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "FailedReasonId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "IsFailed",
                schema: "base",
                table: "Project");
        }
    }
}
