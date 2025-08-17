using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class notificationSuccessFailedStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                schema: "base",
                table: "Notification",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailedText",
                schema: "base",
                table: "Notification",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FailedTime",
                schema: "base",
                table: "Notification",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuccessId",
                schema: "base",
                table: "Notification",
                type: "nvarchar(127)",
                maxLength: 127,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cost",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "FailedText",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "FailedTime",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "SuccessId",
                schema: "base",
                table: "Notification");
        }
    }
}
