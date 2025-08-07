using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class a : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission");

            migrationBuilder.RenameColumn(
                name: "UserId",
                schema: "base",
                table: "Permission",
                newName: "UserRoleId");

            migrationBuilder.RenameIndex(
                name: "IX_Permission_UserId",
                schema: "base",
                table: "Permission",
                newName: "IX_Permission_UserRoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_UserRole_UserRoleId",
                schema: "base",
                table: "Permission",
                column: "UserRoleId",
                principalSchema: "base",
                principalTable: "UserRole",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_UserRole_UserRoleId",
                schema: "base",
                table: "Permission");

            migrationBuilder.RenameColumn(
                name: "UserRoleId",
                schema: "base",
                table: "Permission",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Permission_UserRoleId",
                schema: "base",
                table: "Permission",
                newName: "IX_Permission_UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
