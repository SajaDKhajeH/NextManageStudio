using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChildEntitiesTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "StudioWorkShiftStaff",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "StudioWorkShift",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "ProjectProjectType",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "ProjectDesc",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "InvoiceChange",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // DOM-01 backfill: children belong to their parent's tenant. Order matters for the shift staff (needs the
            // shifts first). Abort if any row cannot be placed (orphans must be fixed by hand first).
            migrationBuilder.Sql("""
                UPDATE c SET c.TenantId = p.TenantId FROM base.InvoiceChange AS c INNER JOIN base.Invoice AS p ON p.Id = c.InvoiceId;
                UPDATE c SET c.TenantId = p.TenantId FROM base.ProjectDesc AS c INNER JOIN base.Project AS p ON p.Id = c.ProjectId;
                UPDATE c SET c.TenantId = p.TenantId FROM base.ProjectProjectType AS c INNER JOIN base.Project AS p ON p.Id = c.ProjectId;
                UPDATE c SET c.TenantId = p.TenantId FROM base.StudioWorkShift AS c INNER JOIN base.StudioWorkDay AS p ON p.Id = c.StudioWorkDayId;
                UPDATE c SET c.TenantId = p.TenantId FROM base.StudioWorkShiftStaff AS c INNER JOIN base.StudioWorkShift AS p ON p.Id = c.StudioWorkShiftId;

                IF EXISTS (SELECT 1 FROM base.InvoiceChange WHERE TenantId = 0)
                   OR EXISTS (SELECT 1 FROM base.ProjectDesc WHERE TenantId = 0)
                   OR EXISTS (SELECT 1 FROM base.ProjectProjectType WHERE TenantId = 0)
                   OR EXISTS (SELECT 1 FROM base.StudioWorkShift WHERE TenantId = 0)
                   OR EXISTS (SELECT 1 FROM base.StudioWorkShiftStaff WHERE TenantId = 0)
                    THROW 50005, 'DOM-01: child rows without a parent tenant; fix the orphans before applying ChildEntitiesTenant.', 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "StudioWorkShiftStaff");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "StudioWorkShift");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "ProjectProjectType");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "ProjectDesc");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "InvoiceChange");
        }
    }
}
