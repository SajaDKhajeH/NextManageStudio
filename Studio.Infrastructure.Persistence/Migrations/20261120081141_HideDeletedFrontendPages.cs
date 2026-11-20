using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HideDeletedFrontendPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FE-LOW-02: AdminDashboard.aspx (20) and Reports.aspx (12) were deleted from the frontend, so hide their menu entries.
            // Written by hand: EF Core drops a seeded `false` on a column configured HasDefaultValue(true), so the model diff never emits this.
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "ShowOnMenu",
                value: false);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)20,
                column: "ShowOnMenu",
                value: false);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)30,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)31,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)32,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)33,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)34,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)35,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)36,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Survey -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // FE-LOW-02: AdminDashboard.aspx (20) and Reports.aspx (12) were deleted from the frontend, so restore their menu entries.
            // Written by hand: EF Core drops a seeded `false` on a column configured HasDefaultValue(true), so the model diff never emits this.
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "ShowOnMenu",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)20,
                column: "ShowOnMenu",
                value: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)30,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)31,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)32,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)33,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)34,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)35,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)36,
                column: "Icon",
                value: "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>");
        }
    }
}
