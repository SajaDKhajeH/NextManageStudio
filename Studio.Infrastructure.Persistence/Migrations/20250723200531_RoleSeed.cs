using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoleSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)8,
                column: "Title",
                value: "فیلمبردار");

            migrationBuilder.InsertData(
                schema: "base",
                table: "Role",
                columns: new[] { "Id", "Name", "Title" },
                values: new object[,]
                {
                    { (byte)7, "Editor", "تدوینگر" },
                    { (byte)9, "EditorSupervisor", "سرپرست تدوین" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)7);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)9);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)8,
                column: "Title",
                value: "فیلم بردار");
        }
    }
}
