using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class seed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Person",
                columns: new[] { "Id", "Active", "Address", "BirthDate", "BirthDateMiladi", "CreatedBy", "CreationTime", "Deleted", "DeletedBy", "DeletedTime", "Desc", "Discriminator", "FirstName", "Gender", "LastName", "MaxPercentForSetDiscount", "Mobile", "ModifiedTime", "ModifieddBy", "Password", "Tel", "TenantId", "UserName" },
                values: new object[] { new Guid("98377e94-9a06-4592-8b76-45b4536839c8"), true, "", null, null, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), false, null, null, "", "User", "منشی", (byte)1, "سیس دار", null, "", null, null, "1", "", 1, "m" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Role",
                columns: new[] { "Id", "RoleId", "UserId" },
                values: new object[] { 2, (byte)5, new Guid("98377e94-9a06-4592-8b76-45b4536839c8") });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "Role",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("98377e94-9a06-4592-8b76-45b4536839c8"));
        }
    }
}
