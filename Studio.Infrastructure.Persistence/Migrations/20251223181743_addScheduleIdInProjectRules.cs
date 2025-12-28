using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addScheduleIdInProjectRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAcceptedRule_Project_ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule");

            migrationBuilder.AlterColumn<long>(
                name: "ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<long>(
                name: "ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAcceptedRule_ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ScheduleId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAcceptedRule_Project_ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAcceptedRule_Schedule_ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ScheduleId",
                principalSchema: "base",
                principalTable: "Schedule",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAcceptedRule_Project_ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAcceptedRule_Schedule_ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule");

            migrationBuilder.DropIndex(
                name: "IX_ProjectAcceptedRule_ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule");

            migrationBuilder.DropColumn(
                name: "ScheduleId",
                schema: "base",
                table: "ProjectAcceptedRule");

            migrationBuilder.AlterColumn<long>(
                name: "ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAcceptedRule_Project_ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
