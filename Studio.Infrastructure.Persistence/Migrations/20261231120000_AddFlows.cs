using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFlows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "FlowActionId",
                schema: "base",
                table: "NotificationSchedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Flow",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    Trigger = table.Column<byte>(type: "tinyint", nullable: false),
                    StepId = table.Column<long>(type: "bigint", nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: true),
                    MinDeposit = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ProjectTypeIds = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CurrentStatusIds = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Flow", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Flow_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FlowEvent",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    Work = table.Column<byte>(type: "tinyint", nullable: true),
                    FromId = table.Column<long>(type: "bigint", nullable: true),
                    ToId = table.Column<long>(type: "bigint", nullable: true),
                    AtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ById = table.Column<long>(type: "bigint", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FlowEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FlowEvent_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FlowEvent_Schedule_ScheduleId",
                        column: x => x.ScheduleId,
                        principalSchema: "base",
                        principalTable: "Schedule",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FlowRun",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    FlowId = table.Column<long>(type: "bigint", nullable: false),
                    FlowTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Trigger = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    AtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ById = table.Column<long>(type: "bigint", nullable: true),
                    State = table.Column<byte>(type: "tinyint", nullable: false),
                    StepId = table.Column<long>(type: "bigint", nullable: true),
                    Work = table.Column<byte>(type: "tinyint", nullable: true),
                    FromStatusId = table.Column<long>(type: "bigint", nullable: true),
                    ToStatusId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedProject = table.Column<bool>(type: "bit", nullable: false),
                    UndoneAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Results = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FlowRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FlowAction",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    FlowId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusId = table.Column<long>(type: "bigint", nullable: true),
                    ReasonId = table.Column<long>(type: "bigint", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ToFather = table.Column<bool>(type: "bit", nullable: false),
                    ToMother = table.Column<bool>(type: "bit", nullable: false),
                    ToManagers = table.Column<bool>(type: "bit", nullable: false),
                    ToSecretaries = table.Column<bool>(type: "bit", nullable: false),
                    ToWorkers = table.Column<bool>(type: "bit", nullable: false),
                    UserIds = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Repeat = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FlowAction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FlowAction_Flow_FlowId",
                        column: x => x.FlowId,
                        principalSchema: "base",
                        principalTable: "Flow",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)50, "<span class='menu-icon'><i class='fas fa-project-diagram'></i></span>", "Flows.aspx", 57, true, "روندها" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSchedule_TenantId_FlowActionId",
                schema: "base",
                table: "NotificationSchedule",
                columns: new[] { "TenantId", "FlowActionId" },
                filter: "[FlowActionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Flow_CreatedById",
                schema: "base",
                table: "Flow",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Flow_TenantId_Enabled",
                schema: "base",
                table: "Flow",
                columns: new[] { "TenantId", "Enabled" },
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_FlowAction_FlowId_Kind",
                schema: "base",
                table: "FlowAction",
                columns: new[] { "FlowId", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FlowEvent_ProjectId",
                schema: "base",
                table: "FlowEvent",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_FlowEvent_ScheduleId",
                schema: "base",
                table: "FlowEvent",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_FlowEvent_TenantId_Id",
                schema: "base",
                table: "FlowEvent",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_FlowRun_TenantId_FlowId_AtUtc",
                schema: "base",
                table: "FlowRun",
                columns: new[] { "TenantId", "FlowId", "AtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FlowRun_TenantId_ProjectId",
                schema: "base",
                table: "FlowRun",
                columns: new[] { "TenantId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FlowRun_TenantId_ScheduleId",
                schema: "base",
                table: "FlowRun",
                columns: new[] { "TenantId", "ScheduleId" });

            // The SMS of the preparation steps (Item.NotificationTemplateId) become flows with the same text, people and repeat rule:
            // on where the studio had it on, off where it only wrote a text of its own. The first step of a board never had one.
            migrationBuilder.Sql("""
                WITH Steps AS (
                    SELECT i.Id, i.TenantId, i.CategoryId, i.Title, i.NotificationTemplateId,
                           ROW_NUMBER() OVER (PARTITION BY i.TenantId, i.CategoryId ORDER BY i.Priority, i.Id) AS Nr
                    FROM base.Item i WHERE i.CategoryId IN (120, 130, 140) AND i.Active = 1 AND i.Deleted = 0)
                INSERT INTO base.Flow (Title, Enabled, [Trigger], StepId, ProjectTypeIds, CurrentStatusIds, CreatedById, TenantId, Deleted)
                SELECT LEFT(N'پیامک مرحله «' + s.Title + N'» (' + CASE s.CategoryId WHEN 120 THEN N'عکس' WHEN 130 THEN N'فیلم' ELSE N'آلبوم' END + N')', 100),
                       CASE WHEN t.Active = 1 AND (t.SendToFather = 1 OR t.SendToMother = 1) THEN 1 ELSE 0 END, 1, s.Id, N'[]', N'[]', t.CreatedById, s.TenantId, 0
                FROM Steps s
                JOIN base.NotificationTemplate t ON t.Id = s.NotificationTemplateId AND t.TenantId = s.TenantId AND t.Deleted = 0
                WHERE s.Nr > 1 AND t.[Key] IN ('DesignerStepChange', 'EditorStepChange', 'AlbumStepChange') AND LTRIM(RTRIM(t.TemplateText)) <> N''
                  AND (t.Active = 1 OR (t.IsBaseTemplate = 0 AND t.TemplateText <> N'پروژه وارد مرحله {{مرحله جاری}} شد'));
                """);
            migrationBuilder.Sql("""
                INSERT INTO base.FlowAction (TenantId, FlowId, Kind, [Text], ToFather, ToMother, ToManagers, ToSecretaries, ToWorkers, UserIds, [Repeat])
                SELECT f.TenantId, f.Id, 5, LEFT(t.TemplateText, 1000), t.SendToFather, t.SendToMother, 0, 0, 0, N'[]', t.RepeatOnReentry
                FROM base.Flow f
                JOIN base.Item i ON i.Id = f.StepId
                JOIN base.NotificationTemplate t ON t.Id = i.NotificationTemplateId;
                """);
            // Sent rows too: "not again for the same project" must hold for what went out before today.
            migrationBuilder.Sql("""
                UPDATE n SET FlowActionId = a.Id
                FROM base.NotificationSchedule n
                JOIN base.Flow f ON f.StepId = n.StepId AND f.TenantId = n.TenantId
                JOIN base.FlowAction a ON a.FlowId = f.Id;

                UPDATE base.NotificationSchedule SET Canceled = 1, CancelDesc = N'پیامک این مرحله خاموش است'
                WHERE StepId IS NOT NULL AND FlowActionId IS NULL AND SentAt IS NULL AND Canceled = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FlowAction",
                schema: "base");

            migrationBuilder.DropTable(
                name: "FlowEvent",
                schema: "base");

            migrationBuilder.DropTable(
                name: "FlowRun",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Flow",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSchedule_TenantId_FlowActionId",
                schema: "base",
                table: "NotificationSchedule");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)50);

            migrationBuilder.DropColumn(
                name: "FlowActionId",
                schema: "base",
                table: "NotificationSchedule");
        }
    }
}
