using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EndDate_For_Project : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FilesDirectory",
                schema: "base",
                table: "Project",
                newName: "VideosDirectory");

            migrationBuilder.AddColumn<string>(
                name: "EndDate",
                schema: "base",
                table: "Project",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDateMiladi",
                schema: "base",
                table: "Project",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()");

            migrationBuilder.AddColumn<string>(
                name: "PicturesDirectory",
                schema: "base",
                table: "Project",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)2,
                column: "Priority",
                value: 10);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)3,
                column: "Priority",
                value: 20);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)4,
                column: "Priority",
                value: 30);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)5,
                column: "Priority",
                value: 40);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)6,
                column: "Priority",
                value: 50);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)7,
                column: "Priority",
                value: 60);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)8,
                column: "Priority",
                value: 70);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)9,
                column: "Priority",
                value: 80);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Priority",
                value: 90);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)11,
                column: "Priority",
                value: 100);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "Priority",
                value: 110);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)13,
                column: "Priority",
                value: 120);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)14,
                column: "Priority",
                value: 130);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15,
                column: "Priority",
                value: 140);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)16, "AddEditProject.aspx", 21, true, "مدیریت پروژه" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)16);

            migrationBuilder.DropColumn(
                name: "EndDate",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "EndDateMiladi",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PicturesDirectory",
                schema: "base",
                table: "Project");

            migrationBuilder.RenameColumn(
                name: "VideosDirectory",
                schema: "base",
                table: "Project",
                newName: "FilesDirectory");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)2,
                column: "Priority",
                value: 2);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)3,
                column: "Priority",
                value: 3);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)4,
                column: "Priority",
                value: 4);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)5,
                column: "Priority",
                value: 5);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)6,
                column: "Priority",
                value: 6);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)7,
                column: "Priority",
                value: 7);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)8,
                column: "Priority",
                value: 8);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)9,
                column: "Priority",
                value: 9);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)10,
                column: "Priority",
                value: 10);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)11,
                column: "Priority",
                value: 11);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)12,
                column: "Priority",
                value: 12);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)13,
                column: "Priority",
                value: 5);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)14,
                column: "Priority",
                value: 11);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15,
                column: "Priority",
                value: 13);
        }
    }
}
