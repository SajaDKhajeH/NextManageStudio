using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class uniueIndexOnUserRoleIdAndRowIdOnDataPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DataPermission_UserRoleId",
                schema: "base",
                table: "DataPermission");

            migrationBuilder.CreateIndex(
                name: "IX_DataPermission_UserRoleId_RowId",
                schema: "base",
                table: "DataPermission",
                columns: new[] { "UserRoleId", "RowId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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
        }
    }
}
