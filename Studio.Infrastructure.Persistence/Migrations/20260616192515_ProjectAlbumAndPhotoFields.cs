using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectAlbumAndPhotoFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AlbumExtraPageCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AlbumPageCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumSizeId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumTypeId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoSelectCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoShotCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoThemeCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotographyDuration",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumSizeId",
                schema: "base",
                table: "Project",
                column: "AlbumSizeId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumTypeId",
                schema: "base",
                table: "Project",
                column: "AlbumTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_AlbumSizeId",
                schema: "base",
                table: "Project",
                column: "AlbumSizeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_AlbumTypeId",
                schema: "base",
                table: "Project",
                column: "AlbumTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumExtraPageCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumPageCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoSelectCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoShotCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoThemeCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotographyDuration",
                schema: "base",
                table: "Project");
        }
    }
}
