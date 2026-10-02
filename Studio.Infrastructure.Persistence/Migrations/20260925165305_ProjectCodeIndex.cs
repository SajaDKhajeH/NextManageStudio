using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectCodeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Project_Code_TenantId",
                schema: "base",
                table: "Project");

            migrationBuilder.RenameIndex(
                name: "IX_Project_Code_TenantId1",
                schema: "base",
                table: "Project",
                newName: "IX_Project_Code_TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_Project_Code_TenantId",
                schema: "base",
                table: "Project",
                newName: "IX_Project_Code_TenantId1");

            migrationBuilder.CreateIndex(
                name: "IX_Project_Code_TenantId",
                schema: "base",
                table: "Project",
                columns: new[] { "Code", "TenantId" },
                unique: true,
                filter: "[Deleted] = 0");
        }
    }
}
