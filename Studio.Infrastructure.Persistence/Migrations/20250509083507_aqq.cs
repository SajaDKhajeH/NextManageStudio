using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class aqq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Child_Item_HospitalId",
                schema: "base",
                table: "Child");

            migrationBuilder.AlterColumn<Guid>(
                name: "HospitalId",
                schema: "base",
                table: "Child",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Child_Item_HospitalId",
                schema: "base",
                table: "Child",
                column: "HospitalId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Child_Item_HospitalId",
                schema: "base",
                table: "Child");

            migrationBuilder.AlterColumn<Guid>(
                name: "HospitalId",
                schema: "base",
                table: "Child",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Child_Item_HospitalId",
                schema: "base",
                table: "Child",
                column: "HospitalId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
