using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_BookingOtp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookingOtp",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Mobile = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CodeHash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    ConsumedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingOtp", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingOtp_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookingOtp_Tenant_Created",
                schema: "base",
                table: "BookingOtp",
                columns: new[] { "TenantId", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingOtp_Tenant_Mobile",
                schema: "base",
                table: "BookingOtp",
                columns: new[] { "TenantId", "Mobile", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingOtp",
                schema: "base");
        }
    }
}
