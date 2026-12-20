using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_TenantInstagram : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Instagram",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(59)",
                maxLength: 59,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1,
                column: "Instagram",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Instagram",
                schema: "base",
                table: "Tenant");
        }
    }
}
