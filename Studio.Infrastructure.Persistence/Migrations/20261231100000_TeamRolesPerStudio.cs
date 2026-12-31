using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Every built-in role is a column of the project team by default: Admin, Designer, Editor and PhotographerInHospital join
    /// the others. The platform admin hides a column per studio (<c>TenantFeatureKeys.ForTeam</c>). Added roles keep their own flag.
    /// </summary>
    public partial class TeamRolesPerStudio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("UPDATE base.Role SET IsTeamColumn = 1 WHERE Id IN (1, 3, 6, 7);");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("UPDATE base.Role SET IsTeamColumn = 0 WHERE Id IN (1, 3, 6, 7);");
    }
}
