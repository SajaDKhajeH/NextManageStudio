using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectReturn",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    FromId = table.Column<long>(type: "bigint", nullable: false),
                    ToId = table.Column<long>(type: "bigint", nullable: true),
                    FromTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ToTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsCorrection = table.Column<bool>(type: "bit", nullable: false),
                    AtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectReturn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectReturn_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectReturn_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectCorrection",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectReturnId = table.Column<long>(type: "bigint", nullable: false),
                    Work = table.Column<byte>(type: "tinyint", nullable: false),
                    DoneAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    DoneById = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectCorrection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectCorrection_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectCorrection_ProjectReturn_ProjectReturnId",
                        column: x => x.ProjectReturnId,
                        principalSchema: "base",
                        principalTable: "ProjectReturn",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCorrection_CreatedById",
                schema: "base",
                table: "ProjectCorrection",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCorrection_Open",
                schema: "base",
                table: "ProjectCorrection",
                columns: new[] { "TenantId", "Work" },
                filter: "[DoneAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCorrection_ProjectReturnId",
                schema: "base",
                table: "ProjectCorrection",
                column: "ProjectReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectReturn_CreatedById",
                schema: "base",
                table: "ProjectReturn",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectReturn_ProjectId",
                schema: "base",
                table: "ProjectReturn",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectReturn_TenantId_ProjectId_Kind",
                schema: "base",
                table: "ProjectReturn",
                columns: new[] { "TenantId", "ProjectId", "Kind" });

            // Hand-written: studios that already use the Alert Center watch corrections from the start (Important, admin and
            // secretary, no SMS). New ones get the same rule with their settings (AlertStore.GetOrCreateSettingsAsync).
            migrationBuilder.Sql("""
                INSERT INTO base.AlertRule (TenantId, Title, Condition, Category, ThresholdHours, Priority, Recipients, ReminderHours, EscalateHours,
                                            CriticalHours, Sms, Enabled, CreatedAtUtc, UpdatedAtUtc)
                SELECT s.TenantId, N'پروژه برگشته برای اصلاح', 'project_correction', 2, 0, 2, 3, 0, 0, 0, 0, 1, SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM base.AlertSettings s
                WHERE NOT EXISTS (SELECT 1 FROM base.AlertRule r WHERE r.TenantId = s.TenantId AND r.Condition = 'project_correction');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM base.AlertRule WHERE Condition = 'project_correction';");

            migrationBuilder.DropTable(
                name: "ProjectCorrection",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectReturn",
                schema: "base");

        }
    }
}
