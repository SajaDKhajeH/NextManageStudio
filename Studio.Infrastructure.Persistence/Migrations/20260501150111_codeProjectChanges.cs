using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class codeProjectChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("update base.Project set Code=cast(id as varchar) where isnull(Code,'') = ''");
            migrationBuilder.CreateIndex(
                name: "IX_Project_Code_TenantId",
                schema: "base",
                table: "Project",
                columns: new[] { "Code", "TenantId" },
                unique: true,
                filter: "[Deleted] = 0 and Code is not null");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Project_Code_TenantId",
                schema: "base",
                table: "Project");
        }
    }
}
