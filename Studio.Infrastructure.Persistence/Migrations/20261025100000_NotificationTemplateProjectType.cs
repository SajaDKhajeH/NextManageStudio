using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificationTemplateProjectType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ProjectTypeId",
                schema: "base",
                table: "NotificationTemplate",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationTemplate_ProjectTypeId_TenantId_Key",
                schema: "base",
                table: "NotificationTemplate",
                columns: new[] { "ProjectTypeId", "TenantId", "Key" },
                unique: true,
                filter: "[ProjectTypeId] IS NOT NULL AND [Deleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationTemplate_Item_ProjectTypeId",
                schema: "base",
                table: "NotificationTemplate",
                column: "ProjectTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NotificationTemplate_Item_ProjectTypeId",
                schema: "base",
                table: "NotificationTemplate");

            migrationBuilder.DropIndex(
                name: "IX_NotificationTemplate_ProjectTypeId_TenantId_Key",
                schema: "base",
                table: "NotificationTemplate");

            migrationBuilder.DropColumn(
                name: "ProjectTypeId",
                schema: "base",
                table: "NotificationTemplate");
        }
    }
}
