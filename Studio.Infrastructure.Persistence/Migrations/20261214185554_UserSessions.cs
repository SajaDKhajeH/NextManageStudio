using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UserSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoginTicket",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RememberMe = table.Column<bool>(type: "bit", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginTicket", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserSession",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Sid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    UserRoleId = table.Column<long>(type: "bigint", nullable: false),
                    RefreshKeyHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RefreshTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PreviousTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    LastSeenUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    IdleExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    AbsoluteExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    RevokedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RevokeReason = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSession", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoginTicket_TenantId_TokenHash",
                schema: "base",
                table: "LoginTicket",
                columns: new[] { "TenantId", "TokenHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoginTicket_TenantId_UserId",
                schema: "base",
                table: "LoginTicket",
                columns: new[] { "TenantId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserSession_TenantId_RefreshKeyHash",
                schema: "base",
                table: "UserSession",
                columns: new[] { "TenantId", "RefreshKeyHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSession_TenantId_Sid",
                schema: "base",
                table: "UserSession",
                columns: new[] { "TenantId", "Sid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSession_TenantId_UserId",
                schema: "base",
                table: "UserSession",
                columns: new[] { "TenantId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoginTicket",
                schema: "base");

            migrationBuilder.DropTable(
                name: "UserSession",
                schema: "base");
        }
    }
}
