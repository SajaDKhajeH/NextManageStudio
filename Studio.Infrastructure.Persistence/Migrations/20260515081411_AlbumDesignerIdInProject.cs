using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlbumDesignerIdInProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AlbumDesignerId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumDesignerStepId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumDesignerId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumDesignerStepId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerStepId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_AlbumDesignerStepId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerStepId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Person_AlbumDesignerId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_AlbumDesignerStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumDesignerStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumDesignerStepId",
                schema: "base",
                table: "Project");
        }
    }
}
