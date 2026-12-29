using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Which roles a studio gets only when the platform admin activates them moves from the code to a column, because the
    /// platform admin can now add roles. No activation and nobody's role changes. May run again.
    /// </summary>
    public partial class PlatformRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('base.Role', 'RequiresActivation') IS NULL
                    ALTER TABLE base.Role ADD RequiresActivation bit NOT NULL CONSTRAINT DF_Role_RequiresActivation DEFAULT 0;
                """);
            migrationBuilder.Sql("UPDATE base.Role SET RequiresActivation = 1 WHERE Id IN (6, 10, 11, 12, 13, 14);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('base.DF_Role_RequiresActivation') IS NOT NULL ALTER TABLE base.Role DROP CONSTRAINT DF_Role_RequiresActivation;
                ALTER TABLE base.Role DROP COLUMN RequiresActivation;
                """);
        }
    }
}
