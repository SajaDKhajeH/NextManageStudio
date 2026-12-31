using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlertReadyRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerUserIds",
                schema: "base",
                table: "Alert",
                type: "varchar(200)",
                unicode: false,
                maxLength: 200,
                nullable: true);

            // Hand-written: the ready-made correction rule also calls the designer or editor of the work. Only rules nobody has
            // edited; the other ready-made rules come from AlertReadyRules when the studio first opens its rules or settings.
            migrationBuilder.Sql("""
                UPDATE base.AlertRule SET Recipients = 7
                WHERE Condition = 'project_correction' AND Recipients = 3 AND CreatedById IS NULL AND UpdatedById IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerUserIds",
                schema: "base",
                table: "Alert");
        }
    }
}
