using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlertCenterV2_Foundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Alert",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<long>(type: "bigint", nullable: false),
                    Condition = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    SourceKind = table.Column<byte>(type: "tinyint", nullable: false),
                    EntityId = table.Column<long>(type: "bigint", nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    OccurrenceKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    FamilyId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CustomerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OwnerUserId = table.Column<long>(type: "bigint", nullable: true),
                    OwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Priority = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    RuleFingerprint = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    AcceptedById = table.Column<long>(type: "bigint", nullable: true),
                    AcceptedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AcceptedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Escalated = table.Column<bool>(type: "bit", nullable: false),
                    EscalatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LastReminderAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alert", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertEvent",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AlertId = table.Column<long>(type: "bigint", nullable: true),
                    RuleId = table.Column<long>(type: "bigint", nullable: true),
                    AtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    ActorUserId = table.Column<long>(type: "bigint", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertOutbox",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AlertId = table.Column<long>(type: "bigint", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertRule",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Condition = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    ThresholdHours = table.Column<int>(type: "int", nullable: false),
                    MinDebtAmount = table.Column<long>(type: "bigint", nullable: true),
                    Priority = table.Column<byte>(type: "tinyint", nullable: false),
                    Recipients = table.Column<byte>(type: "tinyint", nullable: false),
                    ReminderHours = table.Column<int>(type: "int", nullable: false),
                    EscalateHours = table.Column<int>(type: "int", nullable: false),
                    CriticalHours = table.Column<int>(type: "int", nullable: false),
                    Sms = table.Column<bool>(type: "bit", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedById = table.Column<long>(type: "bigint", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertRule", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertSettings",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    FinanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ProjectEnabled = table.Column<bool>(type: "bit", nullable: false),
                    PhotoEnabled = table.Column<bool>(type: "bit", nullable: false),
                    VideoEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AlbumEnabled = table.Column<bool>(type: "bit", nullable: false),
                    TrackEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ScheduleEnabled = table.Column<bool>(type: "bit", nullable: false),
                    DigestEnabled = table.Column<bool>(type: "bit", nullable: false),
                    DigestTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    LastDigestLocalDate = table.Column<DateTime>(type: "date", nullable: true),
                    QuietStart = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    QuietEnd = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    DailySmsCap = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedById = table.Column<long>(type: "bigint", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertUserState",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AlertId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ReadAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    SnoozeUntilUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertUserState", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductionTransition",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    FromId = table.Column<long>(type: "bigint", nullable: true),
                    ToId = table.Column<long>(type: "bigint", nullable: true),
                    EnteredAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ChangedById = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionTransition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionTransition_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AlertRuleScope",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    ValueId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertRuleScope", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertRuleScope_AlertRule_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "base",
                        principalTable: "AlertRule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)38, "<span class='menu-icon'><i class='fas fa-exclamation-circle'></i></span>", "AlertCenter.aspx", 5, true, "مرکز هشدارها" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "Title" },
                values: new object[] { (short)39, "<span class='menu-icon'><i class='fas fa-bell'></i></span>", "AlertSettings.aspx", 6, "مدیریت قوانین و تنظیمات هشدار" });

            migrationBuilder.CreateIndex(
                name: "IX_Alert_Tenant_Created",
                schema: "base",
                table: "Alert",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Alert_Tenant_Rule",
                schema: "base",
                table: "Alert",
                columns: new[] { "TenantId", "RuleId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Alert_Tenant_State",
                schema: "base",
                table: "Alert",
                columns: new[] { "TenantId", "Status", "Category", "Priority" });

            migrationBuilder.CreateIndex(
                name: "UX_Alert_ActiveSource",
                schema: "base",
                table: "Alert",
                columns: new[] { "TenantId", "Condition", "SourceKind", "SourceId", "OccurrenceKey" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AlertEvent_Tenant_Alert",
                schema: "base",
                table: "AlertEvent",
                columns: new[] { "TenantId", "AlertId", "AtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AlertOutbox_Pending",
                schema: "base",
                table: "AlertOutbox",
                columns: new[] { "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AlertOutbox_User_Sent",
                schema: "base",
                table: "AlertOutbox",
                columns: new[] { "TenantId", "UserId", "SentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_AlertOutbox_Key",
                schema: "base",
                table: "AlertOutbox",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertRule_Tenant_Condition",
                schema: "base",
                table: "AlertRule",
                columns: new[] { "TenantId", "Condition", "Enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_AlertRuleScope_Tenant_Kind_Value",
                schema: "base",
                table: "AlertRuleScope",
                columns: new[] { "TenantId", "Kind", "ValueId" });

            migrationBuilder.CreateIndex(
                name: "UX_AlertRuleScope_Rule_Kind_Value",
                schema: "base",
                table: "AlertRuleScope",
                columns: new[] { "RuleId", "Kind", "ValueId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_AlertSettings_Tenant",
                schema: "base",
                table: "AlertSettings",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertUserState_Tenant_User",
                schema: "base",
                table: "AlertUserState",
                columns: new[] { "TenantId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "UX_AlertUserState_Alert_User",
                schema: "base",
                table: "AlertUserState",
                columns: new[] { "AlertId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTransition_Project",
                schema: "base",
                table: "ProductionTransition",
                columns: new[] { "TenantId", "ProjectId", "Kind", "EnteredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTransition_ProjectId",
                schema: "base",
                table: "ProductionTransition",
                column: "ProjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Alert",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertEvent",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertOutbox",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertRuleScope",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertSettings",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertUserState",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProductionTransition",
                schema: "base");

            migrationBuilder.DropTable(
                name: "AlertRule",
                schema: "base");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)38);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)39);
        }
    }
}
