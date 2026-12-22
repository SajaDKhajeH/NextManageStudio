using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_HallTopic_DropPatternOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HallTopic_BookingPattern_PatternOverrideId",
                schema: "base",
                table: "HallTopic");

            migrationBuilder.DropIndex(
                name: "IX_HallTopic_PatternOverrideId",
                schema: "base",
                table: "HallTopic");

            migrationBuilder.DropColumn(
                name: "PatternOverrideId",
                schema: "base",
                table: "HallTopic");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PatternOverrideId",
                schema: "base",
                table: "HallTopic",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HallTopic_PatternOverrideId",
                schema: "base",
                table: "HallTopic",
                column: "PatternOverrideId");

            migrationBuilder.AddForeignKey(
                name: "FK_HallTopic_BookingPattern_PatternOverrideId",
                schema: "base",
                table: "HallTopic",
                column: "PatternOverrideId",
                principalSchema: "base",
                principalTable: "BookingPattern",
                principalColumn: "Id");
        }
    }
}
