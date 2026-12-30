using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StepSms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RepeatOnReentry",
                schema: "base",
                table: "NotificationTemplate",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "StepId",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TenantId_EntityId_StepId",
                schema: "base",
                table: "NotificationSchedule",
                columns: new[] { "TenantId", "EntityId", "StepId" },
                unique: true,
                filter: "[StepId] IS NOT NULL AND [SentAt] IS NULL AND [Canceled] = 0 AND [Deleted] = 0");

            // Studios could switch these on before, but nothing was ever sent. They start off, so that no customer is texted
            // without the studio deciding it now; the texts and recipients stay.
            migrationBuilder.Sql("""
                UPDATE base.NotificationTemplate SET Active = 0
                WHERE Active = 1 AND [Key] IN ('DesignerStepChange', 'EditorStepChange', 'AlbumStepChange');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TenantId_EntityId_StepId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "StepId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "RepeatOnReentry",
                schema: "base",
                table: "NotificationTemplate");
        }
    }
}
