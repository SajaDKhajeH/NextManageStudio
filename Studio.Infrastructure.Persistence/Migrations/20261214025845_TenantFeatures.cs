using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TenantFeature",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantFeature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantFeature_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenantFeature_TenantId_Key",
                schema: "base",
                table: "TenantFeature",
                columns: new[] { "TenantId", "Key" },
                unique: true);

            // No tenant has any module yet, so the survey switches go off as SurveyEnabledStore.SetEnabledAsync(false)
            // does it: unsent invitations are cancelled (Manual = 1, Scheduled = 2 -> Cancelled = 7) and pending reminders
            // of sent ones (4) are dropped. Giving the module back and switching it on again replays nothing.
            migrationBuilder.Sql(@"
UPDATE [base].[SurveySetting] SET [Enabled] = 0 WHERE [Enabled] = 1;
UPDATE [base].[SurveyInvitation]
    SET [Status] = 7, [CancelledAtUtc] = SYSUTCDATETIME(), [StatusReason] = N'نظرسنجی غیرفعال شد'
    WHERE [Status] IN (1, 2);
UPDATE [base].[SurveyInvitation] SET [ReminderDueAtUtc] = NULL WHERE [Status] = 4 AND [ReminderDueAtUtc] IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantFeature",
                schema: "base");
        }
    }
}
