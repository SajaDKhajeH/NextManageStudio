using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectChecklist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "CreationTime",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.AddColumn<Guid>(
                name: "DoneById",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DoneTime",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_DoneById",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "DoneById");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Person_DoneById",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "DoneById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Person_DoneById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_DoneById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "DoneById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "DoneTime",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedById",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "CreationTime",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()");
        }
    }
}
