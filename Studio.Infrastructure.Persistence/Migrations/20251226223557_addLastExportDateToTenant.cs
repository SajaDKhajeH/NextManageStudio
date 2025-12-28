using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addLastExportDateToTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastExportDate",
                schema: "base",
                table: "Tenant",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1,
                column: "LastExportDate",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastExportDate",
                schema: "base",
                table: "Tenant");
        }
    }
}
