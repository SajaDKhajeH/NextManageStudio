using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificationScheduleCancelDesc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CanceledById",
                schema: "base",
                table: "Schedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelDesc",
                schema: "base",
                table: "NotificationSchedule",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_CanceledById",
                schema: "base",
                table: "Schedule",
                column: "CanceledById");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_CanceledById",
                schema: "base",
                table: "Schedule",
                column: "CanceledById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_CanceledById",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_CanceledById",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "CanceledById",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "CancelDesc",
                schema: "base",
                table: "NotificationSchedule");
        }
    }
}
