using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SiteChosenSample : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "SampleMediaId",
                schema: "base",
                table: "BookingRequest",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_Sample",
                schema: "base",
                table: "BookingRequest",
                column: "SampleMediaId",
                filter: "[SampleMediaId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_BookingRequest_SiteMedia_SampleMediaId",
                schema: "base",
                table: "BookingRequest",
                column: "SampleMediaId",
                principalSchema: "base",
                principalTable: "SiteMedia",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BookingRequest_SiteMedia_SampleMediaId",
                schema: "base",
                table: "BookingRequest");

            migrationBuilder.DropIndex(
                name: "IX_BookingRequest_Sample",
                schema: "base",
                table: "BookingRequest");

            migrationBuilder.DropColumn(
                name: "SampleMediaId",
                schema: "base",
                table: "BookingRequest");
        }
    }
}
