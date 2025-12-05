using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class changeDashboardicon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)1,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Dashboard -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n           <path d='M3 13h8V3H3v10zm2-8h4v6H5V5zm16-2h-8v10h8V3zm-2 8h-4V5h4v6zM3 21h8v-8H3v8zm2-6h4v4H5v-4zm16-2h-8v10h8V13zm-2 8h-4v-4h4v4z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)1,
                column: "Icon",
                value: "<span class='menu-icon'>\\r\\n    <span class='svg-icon svg-icon-2'>\\r\\n        <!-- Icon: Dashboard -->\\r\\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\\r\\n           <path d='M3 13h8V3H3v10zm2-8h4v6H5V5zm16-2h-8v10h8V3zm-2 8h-4V5h4v6zM3 21h8v-8H3v8zm2-6h4v4H5v-4zm16-2h-8v10h8V13zm-2 8h-4v-4h4v4z' fill='black'/>\\r\\n        </svg>\\r\\n    </span>\\r\\n</span>");
        }
    }
}
