using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectListPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Transaction_TenantId_FamilyId",
                schema: "base",
                table: "Transaction",
                columns: new[] { "TenantId", "FamilyId" })
                .Annotation("SqlServer:Include", new[] { "Deleted", "BedPrice", "BesPrice" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_TenantId_ProjectId_CreationTime",
                schema: "base",
                table: "ProjectLog",
                columns: new[] { "TenantId", "ProjectId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Project_TenantId_StatusId_CreationTime",
                schema: "base",
                table: "Project",
                columns: new[] { "TenantId", "StatusId", "CreationTime" },
                filter: "[Deleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transaction_TenantId_FamilyId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropIndex(
                name: "IX_ProjectLog_TenantId_ProjectId_CreationTime",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.DropIndex(
                name: "IX_Project_TenantId_StatusId_CreationTime",
                schema: "base",
                table: "Project");
        }
    }
}
