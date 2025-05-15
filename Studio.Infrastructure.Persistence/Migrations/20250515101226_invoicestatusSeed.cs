using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class invoicestatusSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "NotificationTemplate",
                schema: "base",
                table: "InvoiceStatus",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "base",
                table: "InvoiceStatus",
                type: "nvarchar(110)",
                maxLength: 110,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "InvoiceStatus",
                columns: new[] { "Id", "CreatedBy", "CreationTime", "Deleted", "DeletedBy", "DeletedTime", "IsEditable", "IsRemovable", "ModifiedTime", "ModifieddBy", "Name", "NotificationTemplate", "Priority", "SendToFather", "SendToMother", "TenantId" },
                values: new object[,]
                {
                    { 1, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "پیش فاکتور", "", 1, false, false, 1 },
                    { 2, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "در انتظار تایید مشتری", "سلام {{عنوان خانواده}} عزیز سفارش شما منتظر تایید شما برای ارسال به چاپخانه هست", 2, false, false, 1 },
                    { 3, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "در انتظار انتخاب توسط مشتری", "", 3, false, false, 1 },
                    { 4, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "آماده برای طراحی", "", 4, false, false, 1 },
                    { 5, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "در دست طراحی", "سلام {{عنوان خانواده}} عزیز سفارش شما در دست طراحی قرار گرفته است", 5, false, false, 1 },
                    { 6, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "آماده برای چاپ", "سلام {{عنوان خانواده}} عزیز سفارش شما آماده چاپ هست", 6, false, false, 1 },
                    { 7, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "ارسال به چاپخانه", "سلام {{عنوان خانواده}} عزیز سفارش شما به چاپخانه ارسال شد", 7, false, false, 1 },
                    { 8, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "آماده تحویل", "سلام {{عنوان خانواده}} عزیز سفارش شما آماده تحویل هست", 8, false, false, 1 },
                    { 9, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, true, false, null, null, "تحویل به مشتری ", "", 9, false, false, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "InvoiceStatus",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.AlterColumn<string>(
                name: "NotificationTemplate",
                schema: "base",
                table: "InvoiceStatus",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "base",
                table: "InvoiceStatus",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(110)",
                oldMaxLength: 110);
        }
    }
}
