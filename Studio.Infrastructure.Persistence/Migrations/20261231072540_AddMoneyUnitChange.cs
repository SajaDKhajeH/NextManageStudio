using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMoneyUnitChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MoneyUnitChange",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ToToman = table.Column<bool>(type: "bit", nullable: false),
                    FingerprintJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConvertedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ConvertedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConvertedJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UndoneAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoneyUnitChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MoneyUnitChange_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MoneyUnitChange_TenantId_Id",
                schema: "base",
                table: "MoneyUnitChange",
                columns: new[] { "TenantId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MoneyUnitChange",
                schema: "base");
        }
    }
}
