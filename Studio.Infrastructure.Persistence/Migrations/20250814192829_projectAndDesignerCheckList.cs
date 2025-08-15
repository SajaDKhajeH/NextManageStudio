using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectAndDesignerCheckList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProjectId",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<byte>(
                name: "CheckListCategory",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId2");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId2",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "CheckListCategory",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "ParentId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProjectId",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
