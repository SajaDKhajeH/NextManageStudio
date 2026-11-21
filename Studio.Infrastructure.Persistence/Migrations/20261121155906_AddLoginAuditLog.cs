using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoginAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoginAuditLog",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Method = table.Column<byte>(type: "tinyint", nullable: false),
                    Outcome = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: true),
                    AttemptedIdentifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Role = table.Column<byte>(type: "tinyint", nullable: true),
                    IpAddress = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginAuditLog", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoginAuditLog_Tenant_Ip_Time",
                schema: "base",
                table: "LoginAuditLog",
                columns: new[] { "TenantId", "IpAddress", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LoginAuditLog_Tenant_Outcome_Time",
                schema: "base",
                table: "LoginAuditLog",
                columns: new[] { "TenantId", "Outcome", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LoginAuditLog_Tenant_Time",
                schema: "base",
                table: "LoginAuditLog",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LoginAuditLog_Tenant_User_Time",
                schema: "base",
                table: "LoginAuditLog",
                columns: new[] { "TenantId", "UserId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoginAuditLog",
                schema: "base");
        }
    }
}
