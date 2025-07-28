using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addProjectToPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Color",
                schema: "base",
                table: "ProjectStatus",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "#808080",
                oldClrType: typeof(string),
                oldType: "nvarchar(8)",
                oldMaxLength: 8,
                oldDefaultValue: "#198754");

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                schema: "base",
                table: "Pay",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pay_ProjectId",
                schema: "base",
                table: "Pay",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pay_Project_ProjectId",
                schema: "base",
                table: "Pay",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pay_Project_ProjectId",
                schema: "base",
                table: "Pay");

            migrationBuilder.DropIndex(
                name: "IX_Pay_ProjectId",
                schema: "base",
                table: "Pay");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "base",
                table: "Pay");

            migrationBuilder.AlterColumn<string>(
                name: "Color",
                schema: "base",
                table: "ProjectStatus",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "#198754",
                oldClrType: typeof(string),
                oldType: "nvarchar(8)",
                oldMaxLength: 8,
                oldDefaultValue: "#808080");
        }
    }
}
