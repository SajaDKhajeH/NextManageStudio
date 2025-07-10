using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChangeSeedsIds_For_Category : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)6);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)9);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)12);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)13);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)15);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)16);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)17);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)18);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)19);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Title",
                value: "نحوه آشنایی");

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[,]
                {
                    { (short)20, true, "نحوه پرداخت" },
                    { (short)30, false, "موضوع عکاسی" },
                    { (short)40, false, " بیمارستان محل تولد" },
                    { (short)50, false, "نوع هزینه" },
                    { (short)60, false, "لوکیشن" },
                    { (short)70, false, "صندوق و بانک" },
                    { (short)80, false, "نوع پروژه" },
                    { (short)90, false, "تجهیزات پروژه" },
                    { (short)100, false, "علت لغو نوبت" },
                    { (short)110, false, "علت عدم موفقیت پروژه" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)20);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)30);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)40);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)50);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)60);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)70);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)80);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)90);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)100);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)110);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Title",
                value: "موضوع عکاسی");

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[,]
                {
                    { (short)6, false, "نحوه آشنایی" },
                    { (short)9, true, "نحوه پرداخت" },
                    { (short)12, false, " بیمارستان محل تولد" },
                    { (short)13, false, "نوع هزینه" },
                    { (short)15, false, "لوکیشن" },
                    { (short)16, false, "صندوق و بانک" },
                    { (short)17, false, "تجهیزات پروژه" },
                    { (short)18, false, "علت لغو نوبت" },
                    { (short)19, false, "علت عدم موفقیت پروژه" }
                });
        }
    }
}
