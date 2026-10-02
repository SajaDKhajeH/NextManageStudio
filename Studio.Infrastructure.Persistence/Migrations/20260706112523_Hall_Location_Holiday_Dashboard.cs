using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Hall_Location_Holiday_Dashboard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item");

            migrationBuilder.AddColumn<long>(
                name: "DefaultProjectTypeId",
                schema: "base",
                table: "Item",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ParentId",
                schema: "base",
                table: "Item",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Holiday",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Holiday", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Holiday_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Item_DefaultProjectTypeId",
                schema: "base",
                table: "Item",
                column: "DefaultProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Item_ParentId",
                schema: "base",
                table: "Item",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CreatedById",
                schema: "base",
                table: "Holiday",
                column: "CreatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_Item_DefaultProjectTypeId",
                schema: "base",
                table: "Item",
                column: "DefaultProjectTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item",
                column: "ItemId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Item_Item_ParentId",
                schema: "base",
                table: "Item",
                column: "ParentId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Item_Item_DefaultProjectTypeId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropForeignKey(
                name: "FK_Item_Item_ParentId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropTable(
                name: "Holiday",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Item_DefaultProjectTypeId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropIndex(
                name: "IX_Item_ParentId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropColumn(
                name: "DefaultProjectTypeId",
                schema: "base",
                table: "Item");

            migrationBuilder.DropColumn(
                name: "ParentId",
                schema: "base",
                table: "Item");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_Item_ItemId",
                schema: "base",
                table: "Item",
                column: "ItemId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }
    }
}
