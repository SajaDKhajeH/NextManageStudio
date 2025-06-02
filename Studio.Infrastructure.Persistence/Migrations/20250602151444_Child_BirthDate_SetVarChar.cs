using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Child_BirthDate_SetVarChar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "BirthDate",
                schema: "base",
                table: "Child",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(10)",
                oldUnicode: false,
                oldFixedLength: true,
                oldMaxLength: 10);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"),
                columns: new[] { "Active", "Deleted", "LastName", "Password" },
                values: new object[] { false, true, "اصلی", "admin" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "BirthDate",
                schema: "base",
                table: "Child",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(10)",
                oldUnicode: false,
                oldMaxLength: 10);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"),
                columns: new[] { "Active", "Deleted", "LastName", "Password" },
                values: new object[] { true, false, "سیستم", "1" });
        }
    }
}
