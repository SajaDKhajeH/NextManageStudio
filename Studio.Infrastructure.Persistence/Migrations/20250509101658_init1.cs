using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class init1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Page_PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropIndex(
                name: "IX_Permission_PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropIndex(
                name: "IX_Permission_UserId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropColumn(
                name: "PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropColumn(
                name: "UserId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Permission",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<short>(
                name: "PageId",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: true,
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Permission",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "PageId",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true);

            migrationBuilder.AddColumn<short>(
                name: "PageId1",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UserId1",
                schema: "base",
                table: "Permission",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Permission_PageId1",
                schema: "base",
                table: "Permission",
                column: "PageId1");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_UserId1",
                schema: "base",
                table: "Permission",
                column: "UserId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Page_PageId1",
                schema: "base",
                table: "Permission",
                column: "PageId1",
                principalSchema: "base",
                principalTable: "Page",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId1",
                schema: "base",
                table: "Permission",
                column: "UserId1",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }
    }
}
