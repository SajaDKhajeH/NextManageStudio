using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class changeMenuAndPageSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)16);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)15, "ManageProject.aspx", 21, true, "مدیریت پروژه" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)16, "AddEditProject.aspx", 21, true, "مدیریت پروژه" });
        }
    }
}
