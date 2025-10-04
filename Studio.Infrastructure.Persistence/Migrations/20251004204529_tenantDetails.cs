using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class tenantDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Address",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tel",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Tenant",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "City", "PostalCode", "State", "Tel" },
                values: new object[] { null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "City",
                schema: "base",
                table: "Tenant");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                schema: "base",
                table: "Tenant");

            migrationBuilder.DropColumn(
                name: "State",
                schema: "base",
                table: "Tenant");

            migrationBuilder.DropColumn(
                name: "Tel",
                schema: "base",
                table: "Tenant");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);
        }
    }
}
