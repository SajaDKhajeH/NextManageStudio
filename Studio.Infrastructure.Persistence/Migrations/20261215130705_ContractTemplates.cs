using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContractTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractAnalysisSessions",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AnalysisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractAnalysisSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractAnalysisSessions_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractManualValues",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    Tag = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UpdatedById = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractManualValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractManualValues_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractPrintLogs",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    VersionId = table.Column<long>(type: "bigint", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    IsPreview = table.Column<bool>(type: "bit", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileData = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractPrintLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractPrintLogs_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractTemplateFields",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VersionId = table.Column<long>(type: "bigint", nullable: false),
                    SlotId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FieldKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Format = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ManualTag = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ManualLabel = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ManualDefault = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Multiline = table.Column<bool>(type: "bit", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTemplateFields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractTemplateFields_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractTemplateProjectTypes",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTemplateProjectTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractTemplateProjectTypes_Item_ProjectTypeId",
                        column: x => x.ProjectTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ContractTemplateProjectTypes_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractTemplates",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CurrentVersionId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_ContractTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractTemplates_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContractTemplateVersions",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OriginalFile = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    TaggedFile = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    AnalysisJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTemplateVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractTemplateVersions_ContractTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "base",
                        principalTable: "ContractTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ContractTemplateVersions_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "Title" },
                values: new object[] { (short)45, "<span class='menu-icon'><i class='fas fa-file-contract'></i></span>", "ContractTemplateEditor.aspx", 130, "قالب قرارداد" });

            migrationBuilder.CreateIndex(
                name: "IX_ContractAnalysisSessions_AnalysisId",
                schema: "base",
                table: "ContractAnalysisSessions",
                column: "AnalysisId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractAnalysisSessions_CreatedById",
                schema: "base",
                table: "ContractAnalysisSessions",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractManualValues_CreatedById",
                schema: "base",
                table: "ContractManualValues",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractManualValues_TenantId_ProjectId_Tag",
                schema: "base",
                table: "ContractManualValues",
                columns: new[] { "TenantId", "ProjectId", "Tag" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractPrintLogs_CreatedById",
                schema: "base",
                table: "ContractPrintLogs",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractPrintLogs_TenantId_ProjectId",
                schema: "base",
                table: "ContractPrintLogs",
                columns: new[] { "TenantId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_ContractPrintLogs_VersionId",
                schema: "base",
                table: "ContractPrintLogs",
                column: "VersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateFields_CreatedById",
                schema: "base",
                table: "ContractTemplateFields",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateFields_VersionId_SlotId",
                schema: "base",
                table: "ContractTemplateFields",
                columns: new[] { "VersionId", "SlotId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateProjectTypes_CreatedById",
                schema: "base",
                table: "ContractTemplateProjectTypes",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateProjectTypes_ProjectTypeId",
                schema: "base",
                table: "ContractTemplateProjectTypes",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateProjectTypes_TemplateId_ProjectTypeId",
                schema: "base",
                table: "ContractTemplateProjectTypes",
                columns: new[] { "TemplateId", "ProjectTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplates_CreatedById",
                schema: "base",
                table: "ContractTemplates",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplates_CurrentVersionId",
                schema: "base",
                table: "ContractTemplates",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplates_TenantId_IsActive",
                schema: "base",
                table: "ContractTemplates",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateVersions_CreatedById",
                schema: "base",
                table: "ContractTemplateVersions",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTemplateVersions_TemplateId_VersionNo",
                schema: "base",
                table: "ContractTemplateVersions",
                columns: new[] { "TemplateId", "VersionNo" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ContractPrintLogs_ContractTemplateVersions_VersionId",
                schema: "base",
                table: "ContractPrintLogs",
                column: "VersionId",
                principalSchema: "base",
                principalTable: "ContractTemplateVersions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractTemplateFields_ContractTemplateVersions_VersionId",
                schema: "base",
                table: "ContractTemplateFields",
                column: "VersionId",
                principalSchema: "base",
                principalTable: "ContractTemplateVersions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractTemplateProjectTypes_ContractTemplates_TemplateId",
                schema: "base",
                table: "ContractTemplateProjectTypes",
                column: "TemplateId",
                principalSchema: "base",
                principalTable: "ContractTemplates",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractTemplates_ContractTemplateVersions_CurrentVersionId",
                schema: "base",
                table: "ContractTemplates",
                column: "CurrentVersionId",
                principalSchema: "base",
                principalTable: "ContractTemplateVersions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContractTemplates_ContractTemplateVersions_CurrentVersionId",
                schema: "base",
                table: "ContractTemplates");

            migrationBuilder.DropTable(
                name: "ContractAnalysisSessions",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractManualValues",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractPrintLogs",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractTemplateFields",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractTemplateProjectTypes",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractTemplateVersions",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ContractTemplates",
                schema: "base");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)45);
        }
    }
}
