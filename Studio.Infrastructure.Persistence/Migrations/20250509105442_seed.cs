using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class seed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Role",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "Title" },
                values: new object[,]
                {
                    { (short)6, "نحوه آشنایی" },
                    { (short)10, "موضوع عکاسی" },
                    { (short)12, " بیمارستان محل تولد" },
                    { (short)13, "نوع هزینه" },
                    { (short)15, "لوکیشن" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Person",
                columns: new[] { "Id", "Active", "Address", "BirthDate", "BirthDateMiladi", "CreatedBy", "CreationTime", "Deleted", "DeletedBy", "DeletedTime", "Desc", "Discriminator", "FirstName", "Gender", "LastName", "MaxPercentForSetDiscount", "Mobile", "ModifiedTime", "ModifieddBy", "Password", "Tel", "TenantId", "UserName" },
                values: new object[] { new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), true, "", null, null, 0L, new DateTime(2025, 5, 9, 14, 24, 42, 383, DateTimeKind.Local).AddTicks(4453), false, null, null, "", "User", "مدیر", (byte)2, "سیستم", null, "", null, null, "1", "", 0, "admin" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Role",
                columns: new[] { "Id", "RoleId", "UserId" },
                values: new object[] { 1, (byte)1, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf") });

            migrationBuilder.AddForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)6);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)10);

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
                table: "Role",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"));

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Role",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }
    }
}
