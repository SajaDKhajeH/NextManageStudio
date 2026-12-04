using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Appointment (Schedule) messages no longer reference the global NotificationTemplate table: a queue row carries a
    /// TemplateKey and the text / recipients / on-off come from the appointment's photo topic at send time
    /// (ProjectTypeNotificationTemplate). Existing appointment rows are converted; the deposit-link marker template
    /// (SchedulePayUrl) becomes the internal "DepositPaymentLink" kind.
    /// </summary>
    public partial class ScheduleMessagesByTopicKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.AlterColumn<long>(
                name: "TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "TemplateKey",
                schema: "base",
                table: "NotificationSchedule",
                type: "varchar(31)",
                unicode: false,
                maxLength: 31,
                nullable: true);

            // Appointment rows: key instead of template id (history rows keep working; the worker only reads the key).
            migrationBuilder.Sql(@"
UPDATE ns
SET ns.TemplateKey = CASE WHEN t.[Key] = 'SchedulePayUrl' THEN 'DepositPaymentLink' ELSE t.[Key] END,
    ns.TemplateId = NULL
FROM base.NotificationSchedule ns
JOIN base.NotificationTemplate t ON t.Id = ns.TemplateId
WHERE ns.EntityName = 'Schedule';");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId_TemplateKey",
                schema: "base",
                table: "NotificationSchedule",
                columns: new[] { "TenantId", "OperationId", "EntityName", "EntityId", "TemplateId", "TemplateKey" },
                unique: true,
                filter: "[OperationId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                column: "TemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Appointment rows go back to a global template of the same key (a live one first).
            migrationBuilder.Sql(@"
UPDATE ns
SET ns.TemplateId = (SELECT TOP 1 t.Id FROM base.NotificationTemplate t
                     WHERE t.TenantId = ns.TenantId
                       AND t.[Key] = CASE WHEN ns.TemplateKey = 'DepositPaymentLink' THEN 'SchedulePayUrl' ELSE ns.TemplateKey END
                     ORDER BY t.Deleted, t.Priority, t.Id)
FROM base.NotificationSchedule ns
WHERE ns.EntityName = 'Schedule' AND ns.TemplateId IS NULL;
DELETE FROM base.NotificationSchedule WHERE TemplateId IS NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId_TemplateKey",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DropColumn(
                name: "TemplateKey",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.AlterColumn<long>(
                name: "TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TenantId_OperationId_EntityName_EntityId_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                columns: new[] { "TenantId", "OperationId", "EntityName", "EntityId", "TemplateId" },
                unique: true,
                filter: "[OperationId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationSchedule_NotificationTemplate_TemplateId",
                schema: "base",
                table: "NotificationSchedule",
                column: "TemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
