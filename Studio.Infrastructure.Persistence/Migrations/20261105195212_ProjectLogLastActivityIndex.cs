using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectLogLastActivityIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectLog_ProjectId",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectId_CreationTime",
                schema: "base",
                table: "ProjectLog",
                columns: new[] { "ProjectId", "CreationTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectLog_ProjectId_CreationTime",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectId");
        }
    }
}
