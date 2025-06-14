using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Tenant",
                columns: new[] { "Id", "Active", "ApiKey", "BusinessName", "CreationTime", "DomainName", "FullName", "Mobile", "WebsiteUrl" },
                values: new object[] { 1, true, "SajadAPIkEYYYYy", "مدیر کل سیستم", new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), "localhost", "سجاد خواجه", "09132391801", "https://localhost:44393" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}
