using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectCheckListItemTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CreatedById",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreationTime",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // SEC-D02 backfill (before the FK exists): every row belongs to its project's tenant; creation info is
            // taken from the last tick (DoneById/DoneTime) or, if never ticked, from the project itself.
            migrationBuilder.Sql("""
                UPDATE c
                SET c.TenantId     = p.TenantId,
                    c.CreatedById  = COALESCE(c.DoneById, p.CreatedById),
                    c.CreationTime = COALESCE(c.DoneTime, p.CreationTime)
                FROM base.ProjectCheckListItem AS c
                INNER JOIN base.Project AS p ON p.Id = c.ProjectId;

                IF EXISTS (SELECT 1 FROM base.ProjectCheckListItem WHERE TenantId = 0 OR CreatedById = 0)
                    THROW 50001, 'ProjectCheckListItem backfill left rows without TenantId/CreatedById', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_CreatedById",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ParentId",
                schema: "base",
                table: "ProjectCheckListItem",
                columns: new[] { "ProjectId", "ParentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Person_CreatedById",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "CreatedById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Person_CreatedById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_CreatedById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ParentId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "CreationTime",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "ProjectCheckListItem");
        }
    }
}
