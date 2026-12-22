using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TwoFactorAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                schema: "base",
                table: "LoginTicket",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "AwaitingSecondFactor",
                schema: "base",
                table: "LoginTicket",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "DataProtectionKeys",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FriendlyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Xml = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TrustedDevice",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PasswordStamp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrustedDevice", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserRecoveryCode",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UsedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRecoveryCode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserTwoFactor",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    Secret = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PendingSecret = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EnabledUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    LastUsedTimeStep = table.Column<long>(type: "bigint", nullable: true),
                    GraceStartedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTwoFactor", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TrustedDevice_TenantId_UserId_TokenHash",
                schema: "base",
                table: "TrustedDevice",
                columns: new[] { "TenantId", "UserId", "TokenHash" });

            migrationBuilder.CreateIndex(
                name: "IX_UserRecoveryCode_TenantId_UserId_CodeHash",
                schema: "base",
                table: "UserRecoveryCode",
                columns: new[] { "TenantId", "UserId", "CodeHash" });

            migrationBuilder.CreateIndex(
                name: "IX_UserTwoFactor_TenantId_UserId",
                schema: "base",
                table: "UserTwoFactor",
                columns: new[] { "TenantId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DataProtectionKeys",
                schema: "base");

            migrationBuilder.DropTable(
                name: "TrustedDevice",
                schema: "base");

            migrationBuilder.DropTable(
                name: "UserRecoveryCode",
                schema: "base");

            migrationBuilder.DropTable(
                name: "UserTwoFactor",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "Attempts",
                schema: "base",
                table: "LoginTicket");

            migrationBuilder.DropColumn(
                name: "AwaitingSecondFactor",
                schema: "base",
                table: "LoginTicket");
        }
    }
}
