using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectTagCascadeRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectTag_Project_ProjectId",
                schema: "base",
                table: "ProjectTag");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectTag_Project_ProjectId",
                schema: "base",
                table: "ProjectTag",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectTag_Project_ProjectId",
                schema: "base",
                table: "ProjectTag");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectTag_Project_ProjectId",
                schema: "base",
                table: "ProjectTag",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }
    }
}
