using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class userRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Active", "DomainName", "WebsiteUrl" },
                values: new object[] { false, "-", "-" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Active", "DomainName", "WebsiteUrl" },
                values: new object[] { true, "localhost", "https://localhost:44393" });
        }
    }
}
