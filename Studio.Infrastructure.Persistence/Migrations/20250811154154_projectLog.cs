using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectLog",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignerStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EditorStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectStatusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectLog_Item_DesignerStepId",
                        column: x => x.DesignerStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectLog_Item_EditorStepId",
                        column: x => x.EditorStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectLog_Item_ProjectStatusId",
                        column: x => x.ProjectStatusId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_ProjectLog_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_DesignerStepId",
                schema: "base",
                table: "ProjectLog",
                column: "DesignerStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_EditorStepId",
                schema: "base",
                table: "ProjectLog",
                column: "EditorStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectStatusId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectStatusId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectLog",
                schema: "base");
        }
    }
}
