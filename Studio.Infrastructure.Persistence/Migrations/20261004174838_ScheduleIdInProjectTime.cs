using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleIdInProjectTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ScheduleId",
                schema: "base",
                table: "ProjectTime",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_ScheduleId",
                schema: "base",
                table: "ProjectTime",
                column: "ScheduleId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectTime_Schedule_ScheduleId",
                schema: "base",
                table: "ProjectTime",
                column: "ScheduleId",
                principalSchema: "base",
                principalTable: "Schedule",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectTime_Schedule_ScheduleId",
                schema: "base",
                table: "ProjectTime");

            migrationBuilder.DropIndex(
                name: "IX_ProjectTime_ScheduleId",
                schema: "base",
                table: "ProjectTime");

            migrationBuilder.DropColumn(
                name: "ScheduleId",
                schema: "base",
                table: "ProjectTime");
        }
    }
}
