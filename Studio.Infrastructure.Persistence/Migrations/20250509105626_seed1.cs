using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class seed1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"),
                column: "CreationTime",
                value: new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"),
                column: "CreationTime",
                value: new DateTime(2025, 5, 9, 14, 24, 42, 383, DateTimeKind.Local).AddTicks(4453));
        }
    }
}
