using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_PublicBookingSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DepositAmount",
                schema: "base",
                table: "SiteProfile",
                type: "decimal(18,0)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "HoldMinutes",
                schema: "base",
                table: "SiteProfile",
                type: "int",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<int>(
                name: "MinLeadMinutes",
                schema: "base",
                table: "SiteProfile",
                type: "int",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<int>(
                name: "OtpDailySmsCap",
                schema: "base",
                table: "SiteProfile",
                type: "int",
                nullable: false,
                defaultValue: 200);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepositAmount",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "HoldMinutes",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "MinLeadMinutes",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "OtpDailySmsCap",
                schema: "base",
                table: "SiteProfile");
        }
    }
}
