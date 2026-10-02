using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedAlbumSizeAndType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[,]
                {
                    { (short)150, false, "سایز آلبوم" },
                    { (short)160, false, "نوع آلبوم" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)150);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)160);
        }
    }
}
