using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SurveySetting",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    DeliveryPolicy = table.Column<byte>(type: "tinyint", nullable: false),
                    LowThreshold = table.Column<int>(type: "int", nullable: false),
                    AutoFollowup = table.Column<bool>(type: "bit", nullable: false),
                    FollowupAssigneeUserId = table.Column<long>(type: "bigint", nullable: true),
                    FollowupWithinHours = table.Column<int>(type: "int", nullable: false),
                    Reminder = table.Column<bool>(type: "bit", nullable: false),
                    ReminderHours = table.Column<int>(type: "int", nullable: false),
                    ExpiryDays = table.Column<int>(type: "int", nullable: false),
                    ConsentRequired = table.Column<bool>(type: "bit", nullable: false),
                    SmsInitialText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SmsReminderText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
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
                    table.PrimaryKey("PK_SurveySetting", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SurveySetting_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SurveyRule",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    TemplateId = table.Column<long>(type: "bigint", nullable: false),
                    DelayHours = table.Column<int>(type: "int", nullable: false),
                    Receiver = table.Column<byte>(type: "tinyint", nullable: false),
                    Mode = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_SurveyRule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SurveyRule_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SurveyTemplate",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    DraftQuestionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PublishedVersionId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_SurveyTemplate", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SurveyTemplate_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SurveyTemplateVersion",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<long>(type: "bigint", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QuestionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                    table.PrimaryKey("PK_SurveyTemplateVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SurveyTemplateVersion_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SurveyTemplateVersion_SurveyTemplate_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "base",
                        principalTable: "SurveyTemplate",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRule_CreatedById",
                schema: "base",
                table: "SurveyRule",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRule_TemplateId",
                schema: "base",
                table: "SurveyRule",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyRule_TenantId_Event",
                schema: "base",
                table: "SurveyRule",
                columns: new[] { "TenantId", "Event" });

            migrationBuilder.CreateIndex(
                name: "IX_SurveySetting_CreatedById",
                schema: "base",
                table: "SurveySetting",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SurveySetting_TenantId",
                schema: "base",
                table: "SurveySetting",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplate_CreatedById",
                schema: "base",
                table: "SurveyTemplate",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplate_PublishedVersionId",
                schema: "base",
                table: "SurveyTemplate",
                column: "PublishedVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplate_TenantId",
                schema: "base",
                table: "SurveyTemplate",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplateVersion_CreatedById",
                schema: "base",
                table: "SurveyTemplateVersion",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplateVersion_TemplateId",
                schema: "base",
                table: "SurveyTemplateVersion",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyTemplateVersion_TenantId_TemplateId_Number",
                schema: "base",
                table: "SurveyTemplateVersion",
                columns: new[] { "TenantId", "TemplateId", "Number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SurveyRule_SurveyTemplate_TemplateId",
                schema: "base",
                table: "SurveyRule",
                column: "TemplateId",
                principalSchema: "base",
                principalTable: "SurveyTemplate",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SurveyTemplate_SurveyTemplateVersion_PublishedVersionId",
                schema: "base",
                table: "SurveyTemplate",
                column: "PublishedVersionId",
                principalSchema: "base",
                principalTable: "SurveyTemplateVersion",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SurveyTemplateVersion_SurveyTemplate_TemplateId",
                schema: "base",
                table: "SurveyTemplateVersion");

            migrationBuilder.DropTable(
                name: "SurveyRule",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SurveySetting",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SurveyTemplate",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SurveyTemplateVersion",
                schema: "base");
        }
    }
}
