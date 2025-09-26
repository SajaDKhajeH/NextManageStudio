using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WorkerFileIdInProjectFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "WorkerFileId",
                schema: "base",
                table: "ProjectFile",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_WorkerFileId",
                schema: "base",
                table: "ProjectFile",
                column: "WorkerFileId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectFile_File_WorkerFileId",
                schema: "base",
                table: "ProjectFile",
                column: "WorkerFileId",
                principalSchema: "base",
                principalTable: "File",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectFile_File_WorkerFileId",
                schema: "base",
                table: "ProjectFile");

            migrationBuilder.DropIndex(
                name: "IX_ProjectFile_WorkerFileId",
                schema: "base",
                table: "ProjectFile");

            migrationBuilder.DropColumn(
                name: "WorkerFileId",
                schema: "base",
                table: "ProjectFile");
        }
    }
}
