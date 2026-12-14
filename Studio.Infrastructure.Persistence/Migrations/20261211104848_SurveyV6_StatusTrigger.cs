using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SurveyV6_StatusTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyTemplateVersion",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyTemplate",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyRule",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SurveyRuleProjectType",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyRuleProjectType", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SurveyRuleProjectType_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SurveyRuleProjectType_SurveyRule_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "base",
                        principalTable: "SurveyRule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRule_TenantId_ProjectStatusId",
                schema: "base",
                table: "SurveyRule",
                columns: new[] { "TenantId", "ProjectStatusId" });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRuleProjectType_CreatedById",
                schema: "base",
                table: "SurveyRuleProjectType",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRuleProjectType_RuleId_ProjectTypeId",
                schema: "base",
                table: "SurveyRuleProjectType",
                columns: new[] { "RuleId", "ProjectTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRuleProjectType_TenantId_ProjectTypeId",
                schema: "base",
                table: "SurveyRuleProjectType",
                columns: new[] { "TenantId", "ProjectTypeId" });

            // V6: legacy rules (event-based, no project status) can never fire; keep them for history but inactive.
            migrationBuilder.Sql("UPDATE [base].[SurveyRule] SET [IsActive] = 0 WHERE [ProjectStatusId] IS NULL AND [IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SurveyRuleProjectType",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_SurveyRule_TenantId_ProjectStatusId",
                schema: "base",
                table: "SurveyRule");

            migrationBuilder.DropColumn(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyTemplateVersion");

            migrationBuilder.DropColumn(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyTemplate");

            migrationBuilder.DropColumn(
                name: "ProjectStatusId",
                schema: "base",
                table: "SurveyRule");
        }
    }
}
