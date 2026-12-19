using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_BankAccountAndPaymentMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "PaymentMode",
                schema: "base",
                table: "SiteProfile",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.CreateTable(
                name: "BankAccountChange",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ChangedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    ImpersonatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OldOwnerName = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: true),
                    OldCardNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
                    OldSheba = table.Column<string>(type: "varchar(26)", unicode: false, maxLength: 26, nullable: true),
                    OldShownOnSite = table.Column<bool>(type: "bit", nullable: true),
                    NewOwnerName = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    NewCardNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
                    NewSheba = table.Column<string>(type: "varchar(26)", unicode: false, maxLength: 26, nullable: true),
                    NewShownOnSite = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccountChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankAccountChange_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BankAccountChange_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankAccountProfile",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    OwnerName = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    CardNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
                    Sheba = table.Column<string>(type: "varchar(26)", unicode: false, maxLength: 26, nullable: true),
                    ShownOnSite = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccountProfile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankAccountProfile_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BankAccountProfile_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankAccountChange_ItemId",
                schema: "base",
                table: "BankAccountChange",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccountChange_TenantId_ItemId_ChangedAtUtc",
                schema: "base",
                table: "BankAccountChange",
                columns: new[] { "TenantId", "ItemId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BankAccountProfile_TenantId",
                schema: "base",
                table: "BankAccountProfile",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_BankAccountProfile_Item",
                schema: "base",
                table: "BankAccountProfile",
                column: "ItemId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankAccountChange",
                schema: "base");

            migrationBuilder.DropTable(
                name: "BankAccountProfile",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "PaymentMode",
                schema: "base",
                table: "SiteProfile");
        }
    }
}
