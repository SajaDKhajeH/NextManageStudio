using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CancelFieldForSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CancelCauseId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelDesc",
                schema: "base",
                table: "Schedule",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCanceled",
                schema: "base",
                table: "Schedule",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_CancelCauseId",
                schema: "base",
                table: "Schedule",
                column: "CancelCauseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_CancelCauseId",
                schema: "base",
                table: "Schedule",
                column: "CancelCauseId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_CancelCauseId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_CancelCauseId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "CancelCauseId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "CancelDesc",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "IsCanceled",
                schema: "base",
                table: "Schedule");
        }
    }
}
