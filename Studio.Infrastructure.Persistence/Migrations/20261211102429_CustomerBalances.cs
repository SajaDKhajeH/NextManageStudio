using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerBalanceOperation",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_CustomerBalanceOperation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerBalanceOperation_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)37, "<span class='menu-icon'>\r\n    <span class='svg-icon svg-icon-2'>\r\n        <!-- Icon: Customer balances -->\r\n        <svg width='24' height='24' viewBox='0 0 24 24' fill='none'>\r\n            <path d='M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm1 15.5V19h-2v-1.52c-1.3-.25-2.4-1-2.9-2.1l1.8-.9c.3.7 1 1.2 1.9 1.2 1 0 1.7-.5 1.7-1.2 0-.8-.6-1.1-2-1.6-1.6-.6-3.2-1.2-3.2-3.1 0-1.4 1-2.5 2.7-2.9V5h2v1.4c1 .2 1.9.8 2.4 1.7l-1.7 1c-.3-.5-.8-.8-1.5-.8-.9 0-1.5.4-1.5 1 0 .7.6.9 1.9 1.4 1.8.7 3.3 1.3 3.3 3.3 0 1.5-1.1 2.6-2.9 3z' fill='black'/>\r\n        </svg>\r\n    </span>\r\n</span>", "CustomerBalances.aspx", 55, true, "بدهکاران و بستانکاران" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerBalanceOperation_CreatedById",
                schema: "base",
                table: "CustomerBalanceOperation",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerBalanceOperation_TenantId_Kind_Key",
                schema: "base",
                table: "CustomerBalanceOperation",
                columns: new[] { "TenantId", "Kind", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerBalanceOperation",
                schema: "base");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)37);
        }
    }
}
