using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DataPermissionCategoryUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DataPermission_UserRoleId_RowId",
                schema: "base",
                table: "DataPermission");

            migrationBuilder.CreateIndex(
                name: "IX_DataPermission_UserRoleId",
                schema: "base",
                table: "DataPermission",
                column: "UserRoleId");

            migrationBuilder.CreateIndex(
                name: "UX_DataPermission_TenantId_UserRoleId_Category_RowId",
                schema: "base",
                table: "DataPermission",
                columns: new[] { "TenantId", "UserRoleId", "Category", "RowId" },
                unique: true,
                filter: "[Deleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DataPermission_UserRoleId",
                schema: "base",
                table: "DataPermission");

            migrationBuilder.DropIndex(
                name: "UX_DataPermission_TenantId_UserRoleId_Category_RowId",
                schema: "base",
                table: "DataPermission");

            migrationBuilder.CreateIndex(
                name: "IX_DataPermission_UserRoleId_RowId",
                schema: "base",
                table: "DataPermission",
                columns: new[] { "UserRoleId", "RowId" },
                unique: true);
        }
    }
}
