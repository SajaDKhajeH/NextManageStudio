using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectTypeNotificationTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectTypeNotificationTemplate",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Key = table.Column<string>(type: "varchar(31)", unicode: false, maxLength: 31, nullable: false),
                    TemplateText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SendToMother = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SendToFather = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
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
                    table.PrimaryKey("PK_ProjectTypeNotificationTemplate", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectTypeNotificationTemplate_Item_ProjectTypeId",
                        column: x => x.ProjectTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectTypeNotificationTemplate_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTypeNotificationTemplate_CreatedById",
                schema: "base",
                table: "ProjectTypeNotificationTemplate",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTypeNotificationTemplate_ProjectTypeId",
                schema: "base",
                table: "ProjectTypeNotificationTemplate",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTypeNotificationTemplate_TenantId_ProjectTypeId_Key",
                schema: "base",
                table: "ProjectTypeNotificationTemplate",
                columns: new[] { "TenantId", "ProjectTypeId", "Key" },
                unique: true,
                filter: "[Deleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectTypeNotificationTemplate",
                schema: "base");
        }
    }
}
