using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SetIcons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)2,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Users -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M16 11.5c1.649 0 3-.911 3-2.5S17.649 6.5 16 6.5c-1.648 0-3 .911-3 2.5s1.352 2.5 3 2.5zM8 11.5c1.649 0 3-.911 3-2.5S9.649 6.5 8 6.5C6.352 6.5 5 7.411 5 9s1.352 2.5 3 2.5zM16 13.5c-1.33 0-4 1.389-4 3V18h8v-1.5c0-1.611-2.67-3-4-3zM8 14.25c-2 0-5 .889-5 2.25V18h10v-1.5c0-1.361-3-2.25-5-2.25z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)3,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Family -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M16.57 15.91c.38-.46.43-1.1.14-1.59A4.002 4.002 0 0013 12.99V12c0-2.21-1.79-4-4-4S5 9.79 5 12v.99a4.002 4.002 0 00-3.71 2.33c-.29.49-.24 1.13.14 1.59l1.15 1.39c.29.34.73.55 1.19.55h10.76c.46 0 .9-.21 1.19-.55l1.15-1.39zM10 14c-1.1 0-1.99-.9-1.99-2S8.9 10 10 10s2 .9 2 2-.9 2-2 2zm9 0a1.98 1.98 0 01-2-2 1.98 1.98 0 012-2' opacity='.3' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)4,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Invoice -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M21 11.5h-4V8h-4v5.5h.828c.8 0 1.559.312 2.117.867l1.758 1.758c.08.081.207.121.32.135a.45.45 0 00.32-.135l1.758-1.758c.558-.555 1.317-.867 2.117-.867H21V2H3v13h6.172c.8 0 1.558-.312 2.117-.867l1.758-1.758a.45.45 0 01.32-.135.45.45 0 01.32.135l1.758 1.758C16.442 14.821 17.2 15.133 18 15.133h3zm-9-7v5H5v-5h7z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)6,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Payment -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M24 4v4H0V4c0-1 .9-2 2-2h20c1 0 2 1 2 2z' fill='black'/>\r\n            <path d='M24 10v8c0 1-.9 2-2 2H2c-1 0-2-1-2-2v-8H0v2c0 1.1.9 2 2 2h20c1.1 0 2-1 2-2v-2h1z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)7,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Inventory -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M20 2H4C3.45 2 3 2.45 3 3v16a1 1 0 001 1h2v1c0 .55.45 1 1 1h10c.55 0 1-.45 1-1v-1h2a1 1 0 001-1V3c0-.55-.45-1-1-1zm-6 14h-4v-4h4v4zm1-6H9V4h6v6z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)8,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Expenses -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M17 17H7c-1.1 0-2 .9-2 2v1h14v-1c0-1.1-.9-2-2-2zM12 3c-1.1 0-2 .9-2 2v10c.53-.27 1.11-.45 1.72-.5a5.12 5.12 0 011-.06c.55 0 1.09 0 1.64.14.55.14 1.1.37 1.64.72V5c0-1.1-.9-2-2-2z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)9,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Send SMS -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M3 3v13h5l5 5 5-5h5V3H3zm15 6h-8v2H9V9H5V7h3V5h1v2h8v2zm1 5.5h-8V11h-3v3.5H5v1h3h8h2v-1h-1z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: SMS Queue -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M19 3H4c-1.1 0-2 .9-2 2v8c0 1.1.9 2 2 2h2v3l4-3h9c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm-2 9H6V6h11v6z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)11,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Basic Info -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M17 17H7c-1.1 0-2 .9-2 2v1h14v-1c0-1.1-.9-2-2-2zm-5-14C7.59 3 4 6.59 4 11s3.59 8 8 8 8-3.59 8-8-3.59-8-8-8zM13 16h-2v-2h2v2zm0-4h-2V7h2v5z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Reports -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M20 4h-3V3H7v1H4v16h16V4zm-5 4h-3V5h3v3zM7 5h3v3H7V5zm3 5H7v3h3v-3zm1 3v-3h3v3h-3zm-4 3v-3h3v3H7zm4 0v-3h3v3h-3zm4 0v-3h3v3h-3zM8 7h1v1H8V7zm4 0h1v1h-1V7zm0 3h1v1h-1v-1z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Project Management -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M3 3v6c0 1.1.9 2 2 2h1v5.667c0 1.611 1.389 2.918 2.999 2.98 1.579-.062 2.953-1.313 2.975-2.876.013-.987-.518-1.887-1.351-2.314C11.999 14.084 12 14.043 12 14v-4h1.99c1.099 0 2-.9 2-2V3H3zm0-2h10v6.01c0 .55-.451 1.01-1.01 1.01H3V1zm10 8V3h8c.551 0 1 .449 1 1v5.01c0 .55-.451 1.01-1.01 1.01H11z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)16,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Photo Editing -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M5.5 7.5c0 .828-.672 1.5-1.5 1.5s-1.5-.672-1.5-1.5c0-.827.672-1.5 1.5-1.5s1.5.673 1.5 1.5zm6-6.5H0v14h12V1zm10 4c0-1.1-.9-2-2-2h-6v14h8V5zm-8 2c0 .552-.448 1-1 1H6v3h4c.552 0 1 .448 1 1v3h4c.552 0 1-.448 1-1v-2c0-.552-.448-1-1-1h-2c-.552 0-1-.448-1-1V5z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)17,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Video Editing -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M3 3v7.126l6 2.753V10h9V5h-9V3H3zm9 8.126L8 8v8.126l4 1.834v1.04c-3.753-.679-4-5.018-4-5.018zm7 8.667v-2.667H8v2.667h11zm3 0h-2v-2.667c0-.527.472-.971 1-.973 0 0 1 .002 1 .973v2.667z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)18,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Sent Messages -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M4 4v14l4-4h7l3 3V8l-3 3H8l-4-4zm16 10v3l-3-3h3z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)20,
                column: "Icon",
                value: "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Management Dashboard -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M4 9h16v2H4zM2 5v14h20V5H2zm0-3h20c1.1 0 2 .938 2 2.063v15.874C24 21.062 23.1 22 22 22H2c-1.1 0-2-.938-2-2.063V4.063C0 2.937.9 2 2 2z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
    }
}
