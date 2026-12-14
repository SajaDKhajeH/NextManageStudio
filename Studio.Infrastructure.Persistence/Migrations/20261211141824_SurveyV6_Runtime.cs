using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SurveyV6_Runtime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EnabledAtUtc",
                schema: "base",
                table: "SurveySetting",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LastTransitionId",
                schema: "base",
                table: "SurveySetting",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "Reminder",
                schema: "base",
                table: "SurveyRule",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // No backlog: transitions that happened before this deployment never create invitations.
            migrationBuilder.Sql(@"UPDATE ss SET
                    ss.LastTransitionId = ISNULL((SELECT MAX(t.Id) FROM [base].[ProductionTransition] t WHERE t.TenantId = ss.TenantId), 0),
                    ss.EnabledAtUtc = CASE WHEN ss.Enabled = 1 THEN GETUTCDATE() ELSE NULL END
                FROM [base].[SurveySetting] ss");

            migrationBuilder.CreateTable(
                name: "SurveyAnswer",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    InvitationId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ResponsesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(4,2)", nullable: true),
                    IsLowAtSubmission = table.Column<bool>(type: "bit", nullable: false),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyAnswer", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SurveyFollowup",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AnswerId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    AssigneeUserId = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    TrackingCaseId = table.Column<long>(type: "bigint", nullable: true),
                    LastTrackId = table.Column<long>(type: "bigint", nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyFollowup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SurveyInvitation",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectStatusId = table.Column<long>(type: "bigint", nullable: false),
                    RuleId = table.Column<long>(type: "bigint", nullable: true),
                    TemplateId = table.Column<long>(type: "bigint", nullable: false),
                    TemplateVersionId = table.Column<long>(type: "bigint", nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EventTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Receiver = table.Column<byte>(type: "tinyint", nullable: false),
                    ApprovedReceiver = table.Column<byte>(type: "tinyint", nullable: true),
                    Mode = table.Column<byte>(type: "tinyint", nullable: false),
                    ApprovedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    ExpiryDays = table.Column<int>(type: "int", nullable: false),
                    ReminderEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ReminderHours = table.Column<int>(type: "int", nullable: false),
                    ConsentRequired = table.Column<bool>(type: "bit", nullable: false),
                    TransitionId = table.Column<long>(type: "bigint", nullable: true),
                    EnteredAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    StatusReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RecipientMask = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReminderDueAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ReminderSentAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ReminderAttemptCount = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    TokenProtected = table.Column<string>(type: "varchar(600)", unicode: false, maxLength: 600, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyInvitation", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyAnswer_TenantId_AnsweredAtUtc",
                schema: "base",
                table: "SurveyAnswer",
                columns: new[] { "TenantId", "AnsweredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_SurveyAnswer_Invitation",
                schema: "base",
                table: "SurveyAnswer",
                column: "InvitationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SurveyFollowup_TenantId_Status",
                schema: "base",
                table: "SurveyFollowup",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_SurveyFollowup_Answer",
                schema: "base",
                table: "SurveyFollowup",
                column: "AnswerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SurveyInvitation_Pending",
                schema: "base",
                table: "SurveyInvitation",
                columns: new[] { "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyInvitation_Tenant_Status",
                schema: "base",
                table: "SurveyInvitation",
                columns: new[] { "TenantId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_SurveyInvitation_ProjectStatus",
                schema: "base",
                table: "SurveyInvitation",
                columns: new[] { "TenantId", "ProjectId", "ProjectStatusId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SurveyInvitation_TokenHash",
                schema: "base",
                table: "SurveyInvitation",
                column: "TokenHash",
                unique: true,
                filter: "[TokenHash] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SurveyAnswer",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SurveyFollowup",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SurveyInvitation",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "EnabledAtUtc",
                schema: "base",
                table: "SurveySetting");

            migrationBuilder.DropColumn(
                name: "LastTransitionId",
                schema: "base",
                table: "SurveySetting");

            migrationBuilder.DropColumn(
                name: "Reminder",
                schema: "base",
                table: "SurveyRule");
        }
    }
}
