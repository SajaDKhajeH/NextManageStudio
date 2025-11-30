using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIconToPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Icon",
                schema: "base",
                table: "Page",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)1,
                column: "Icon",
                value: "<span class='menu-icon'>\\r\\n    <span class='svg-icon svg-icon-2'>\\r\\n        <!-- Icon: Dashboard -->\\r\\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\\r\\n           <path d='M3 13h8V3H3v10zm2-8h4v6H5V5zm16-2h-8v10h8V3zm-2 8h-4V5h4v6zM3 21h8v-8H3v8zm2-6h4v4H5v-4zm16-2h-8v10h8V13zm-2 8h-4v-4h4v4z' fill='black'/>\\r\\n        </svg>\\r\\n    </span>\\r\\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)2,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)3,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)4,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)6,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)7,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)8,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)9,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)11,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)16,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)17,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)18,
                column: "Icon",
                value: null);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)20,
                column: "Icon",
                value: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Icon",
                schema: "base",
                table: "Page");
        }
    }
}
