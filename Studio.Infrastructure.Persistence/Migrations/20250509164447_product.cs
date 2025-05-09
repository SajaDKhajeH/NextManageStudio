using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class product : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Page_PageId",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission");

            migrationBuilder.AddColumn<bool>(
                name: "Active",
                schema: "base",
                table: "Product",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "BuyPriceInitialInventory",
                schema: "base",
                table: "Product",
                type: "decimal(18,0)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CheckInventory",
                schema: "base",
                table: "Product",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Desc",
                schema: "base",
                table: "Product",
                type: "nvarchar(1001)",
                maxLength: 1001,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GroupId",
                schema: "base",
                table: "Product",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "InitialInventoryCount",
                schema: "base",
                table: "Product",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                schema: "base",
                table: "Product",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SalePrice",
                schema: "base",
                table: "Product",
                type: "decimal(18,0)",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Permission",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "PageId",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "ProductGroup",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(1001)", maxLength: 1001, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Desc = table.Column<string>(type: "nvarchar(1001)", maxLength: 1001, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifieddBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductGroup", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "ProductGroup",
                columns: new[] { "Id", "Active", "CreatedBy", "CreationTime", "Deleted", "DeletedBy", "DeletedTime", "Desc", "ModifiedTime", "ModifieddBy", "TenantId", "Title" },
                values: new object[,]
                {
                    { 4, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "شاسی" },
                    { 5, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 7, 803, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "قاب" },
                    { 6, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 15, 430, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "چاپ" },
                    { 7, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 17, 10, 12, 18, 200, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "آلبوم" },
                    { 8, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 17, 10, 12, 24, 717, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "ترکیبی" },
                    { 9, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 22, 12, 10, 47, 947, DateTimeKind.Unspecified), false, null, null, null, null, null, 0, "فایل ادیت شده" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Product_GroupId",
                schema: "base",
                table: "Product",
                column: "GroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Page_PageId",
                schema: "base",
                table: "Permission",
                column: "PageId",
                principalSchema: "base",
                principalTable: "Page",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Product_ProductGroup_GroupId",
                schema: "base",
                table: "Product",
                column: "GroupId",
                principalSchema: "base",
                principalTable: "ProductGroup",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Page_PageId",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_Product_ProductGroup_GroupId",
                schema: "base",
                table: "Product");

            migrationBuilder.DropTable(
                name: "ProductGroup",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Product_GroupId",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "Active",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "BuyPriceInitialInventory",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "CheckInventory",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "Desc",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "GroupId",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "InitialInventoryCount",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "Priority",
                schema: "base",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "SalePrice",
                schema: "base",
                table: "Product");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "base",
                table: "Permission",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<short>(
                name: "PageId",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: true,
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Page_PageId",
                schema: "base",
                table: "Permission",
                column: "PageId",
                principalSchema: "base",
                principalTable: "Page",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Person_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }
    }
}
