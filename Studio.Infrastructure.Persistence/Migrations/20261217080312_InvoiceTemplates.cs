using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvoiceTemplates",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImageData = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ImageWidth = table.Column<int>(type: "int", nullable: false),
                    ImageHeight = table.Column<int>(type: "int", nullable: false),
                    PaperSize = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Orientation = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LayoutJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                    table.PrimaryKey("PK_InvoiceTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceTemplates_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "Title" },
                values: new object[] { (short)46, "<span class='menu-icon'><i class='fas fa-file-invoice'></i></span>", "InvoiceTemplateEditor.aspx", 131, "قالب فاکتور" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceTemplates_CreatedById",
                schema: "base",
                table: "InvoiceTemplates",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "UX_InvoiceTemplates_Tenant",
                schema: "base",
                table: "InvoiceTemplates",
                column: "TenantId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvoiceTemplates",
                schema: "base");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)46);
        }
    }
}
