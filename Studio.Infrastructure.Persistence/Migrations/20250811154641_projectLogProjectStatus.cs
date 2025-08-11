using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectLogProjectStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLog_Item_ProjectStatusId",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLog_ProjectStatus_ProjectStatusId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectStatusId",
                principalSchema: "base",
                principalTable: "ProjectStatus",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLog_ProjectStatus_ProjectStatusId",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLog_Item_ProjectStatusId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectStatusId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
