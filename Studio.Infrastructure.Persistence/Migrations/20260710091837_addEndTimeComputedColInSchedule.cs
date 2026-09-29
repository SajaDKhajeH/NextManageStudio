using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class addEndTimeComputedColInSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "EndTime",
                schema: "base",
                table: "Schedule",
                type: "time",
                nullable: true,
                computedColumnSql: "CAST(DATEADD(minute, [Duration], CAST('1900-01-01' AS datetime) + CAST([Time] AS datetime)) AS time)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndTime",
                schema: "base",
                table: "Schedule");
        }
    }
}
