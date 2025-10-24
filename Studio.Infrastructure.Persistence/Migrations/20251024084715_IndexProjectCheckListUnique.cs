using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IndexProjectCheckListUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ItemId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ItemId",
                schema: "base",
                table: "ProjectCheckListItem",
                columns: new[] { "ProjectId", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ItemId",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId_ItemId",
                schema: "base",
                table: "ProjectCheckListItem",
                columns: new[] { "ProjectId", "ItemId" });
        }
    }
}
