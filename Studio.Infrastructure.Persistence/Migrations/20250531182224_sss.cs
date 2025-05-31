using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class sss : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Family_Person_FatherId",
                schema: "base",
                table: "Family");

            migrationBuilder.DropForeignKey(
                name: "FK_Family_Person_MotherId",
                schema: "base",
                table: "Family");

            migrationBuilder.AlterColumn<Guid>(
                name: "MotherId",
                schema: "base",
                table: "Family",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "FatherId",
                schema: "base",
                table: "Family",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Family_Person_FatherId",
                schema: "base",
                table: "Family",
                column: "FatherId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Family_Person_MotherId",
                schema: "base",
                table: "Family",
                column: "MotherId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Family_Person_FatherId",
                schema: "base",
                table: "Family");

            migrationBuilder.DropForeignKey(
                name: "FK_Family_Person_MotherId",
                schema: "base",
                table: "Family");

            migrationBuilder.AlterColumn<Guid>(
                name: "MotherId",
                schema: "base",
                table: "Family",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FatherId",
                schema: "base",
                table: "Family",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Family_Person_FatherId",
                schema: "base",
                table: "Family",
                column: "FatherId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Family_Person_MotherId",
                schema: "base",
                table: "Family",
                column: "MotherId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
