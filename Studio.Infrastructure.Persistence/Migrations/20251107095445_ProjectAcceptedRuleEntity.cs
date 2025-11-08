using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectAcceptedRuleEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectAcceptedRule",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    AcceptedDesc = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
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
                    table.PrimaryKey("PK_ProjectAcceptedRule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectAcceptedRule_Item_ProjectTypeId",
                        column: x => x.ProjectTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectAcceptedRule_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectAcceptedRule_Person_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectAcceptedRule_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAcceptedRule_CreatedById",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAcceptedRule_CustomerId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAcceptedRule_ProjectId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAcceptedRule_ProjectTypeId",
                schema: "base",
                table: "ProjectAcceptedRule",
                column: "ProjectTypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectAcceptedRule",
                schema: "base");
        }
    }
}
