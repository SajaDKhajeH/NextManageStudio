using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DeliveryDateForPhotoVideoAlbum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectVideo",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectPhoto",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectAlbum",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Role",
                columns: new[] { "Id", "Name", "Title" },
                values: new object[,]
                {
                    { (byte)10, "Helishot", "هلی شات - fpv" },
                    { (byte)11, "Crane", "کرین" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)10);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: (byte)11);

            migrationBuilder.DropColumn(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectVideo");

            migrationBuilder.DropColumn(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectPhoto");

            migrationBuilder.DropColumn(
                name: "DeliveryDate",
                schema: "base",
                table: "ProjectAlbum");
        }
    }
}
