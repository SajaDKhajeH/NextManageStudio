using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SurveyV6_Dispatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TrackingTypeId",
                schema: "base",
                table: "SurveySetting",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SurveyOptOut",
                schema: "base",
                table: "Person",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: 1L,
                column: "SurveyOptOut",
                value: false);

            migrationBuilder.AddForeignKey(
                name: "FK_SurveyFollowup_SurveyAnswer_AnswerId",
                schema: "base",
                table: "SurveyFollowup",
                column: "AnswerId",
                principalSchema: "base",
                principalTable: "SurveyAnswer",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SurveyFollowup_SurveyAnswer_AnswerId",
                schema: "base",
                table: "SurveyFollowup");

            migrationBuilder.DropColumn(
                name: "TrackingTypeId",
                schema: "base",
                table: "SurveySetting");

            migrationBuilder.DropColumn(
                name: "SurveyOptOut",
                schema: "base",
                table: "Person");
        }
    }
}
