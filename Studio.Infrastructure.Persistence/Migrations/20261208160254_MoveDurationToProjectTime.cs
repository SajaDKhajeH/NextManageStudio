using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Moves the shooting duration from ProjectPhoto to ProjectTime and drops the location rental cost (its data is
    /// intentionally discarded). A time that still has no duration takes it from an appointment of the same project:
    /// the linked one first, then the same date and time, then the same date, then the latest.
    /// </summary>
    public partial class MoveDurationToProjectTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Duration",
                schema: "base",
                table: "ProjectTime",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE pt SET pt.Duration = ph.Duration
FROM base.ProjectTime pt
CROSS APPLY
(
    SELECT TOP (1) p.Duration
    FROM base.ProjectPhoto p
    WHERE p.ProjectTimeId = pt.Id AND p.Deleted = 0 AND p.Duration > 0
    ORDER BY p.Id DESC
) ph;");

            migrationBuilder.Sql(@"
UPDATE pt SET pt.Duration = sc.Duration
FROM base.ProjectTime pt
CROSS APPLY
(
    SELECT TOP (1) s.Duration
    FROM base.Schedule s
    WHERE s.TenantId = pt.TenantId AND s.Deleted = 0 AND s.IsCanceled = 0 AND s.Duration > 0
      AND (s.Id = pt.ScheduleId OR s.ProjectId = pt.ProjectId)
    ORDER BY CASE
                 WHEN s.Id = pt.ScheduleId THEN 0
                 WHEN s.[Date] = pt.[Date] AND s.[Time] = pt.[Time] THEN 1
                 WHEN s.[Date] = pt.[Date] THEN 2
                 ELSE 3
             END, s.Id DESC
) sc
WHERE pt.Duration IS NULL;");

            migrationBuilder.DropColumn(
                name: "Duration",
                schema: "base",
                table: "ProjectPhoto");

            migrationBuilder.DropColumn(
                name: "Cost_Amount",
                schema: "base",
                table: "ProjectTime");

            migrationBuilder.DropColumn(
                name: "Cost_IsToman",
                schema: "base",
                table: "ProjectTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Amount",
                schema: "base",
                table: "ProjectTime",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "Cost_IsToman",
                schema: "base",
                table: "ProjectTime",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Duration",
                schema: "base",
                table: "ProjectPhoto",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE p SET p.Duration = pt.Duration
FROM base.ProjectPhoto p
JOIN base.ProjectTime pt ON pt.Id = p.ProjectTimeId;");

            migrationBuilder.DropColumn(
                name: "Duration",
                schema: "base",
                table: "ProjectTime");
        }
    }
}
