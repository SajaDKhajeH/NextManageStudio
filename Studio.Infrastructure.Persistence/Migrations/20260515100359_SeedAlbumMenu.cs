using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedAlbumMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)21, "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Album Editing -->\r\n<svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n  <rect x='3' y='3' width='18' height='18' rx='2' stroke='black' stroke-width='2' fill='none'/>\r\n  <circle cx='8.5' cy='8.5' r='2' fill='black'/>\r\n  <path d='M3 17 L8 12 L12 16 L16 11 L21 16 V19 C21 20.1 20.1 21 19 21 H5 C3.9 21 3 20.1 3 19 Z' fill='black'/>\r\n</svg>\r\n    </span>\r\n</span>", "DesignerProcessAlbum.aspx", 29, true, "آماده سازی آلبوم" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)21);
        }
    }
}
