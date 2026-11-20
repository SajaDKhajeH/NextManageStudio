using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[,]
                {
                    { (short)30, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyDashboard.aspx", 120, true, "داشبورد نظرسنجی" },
                    { (short)31, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyTemplates.aspx", 121, true, "پرسشنامه‌ها" },
                    { (short)32, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyRules.aspx", 122, true, "قوانین ارسال نظرسنجی" },
                    { (short)33, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyResponses.aspx", 123, true, "پاسخ‌ها و پیگیری" },
                    { (short)34, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyReports.aspx", 124, true, "گزارش‌های نظرسنجی" },
                    { (short)35, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveySettings.aspx", 125, true, "تنظیمات نظرسنجی" },
                    { (short)36, "<span class='menu-icon'>\n    <span class='svg-icon svg-icon-2'>\n        <!-- Icon: Survey -->\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\n            <path d='M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z' fill='black'/>\n        </svg>\n    </span>\n</span>", "SurveyGuide.aspx", 126, true, "راهنمای نظرسنجی" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)30);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)31);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)32);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)33);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)34);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)35);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)36);
        }
    }
}
