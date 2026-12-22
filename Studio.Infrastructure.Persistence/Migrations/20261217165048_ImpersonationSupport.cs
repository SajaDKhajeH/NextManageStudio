using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImpersonationSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImpersonatorUserName",
                schema: "base",
                table: "UserSession",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImpersonationGrant",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    UserRoleId = table.Column<long>(type: "bigint", nullable: false),
                    PlatformUserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AllowWrite = table.Column<bool>(type: "bit", nullable: false),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CodeExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ConsumedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Sid = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EndedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImpersonationGrant", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImpersonationGrant_TenantId_CodeHash",
                schema: "base",
                table: "ImpersonationGrant",
                columns: new[] { "TenantId", "CodeHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImpersonationGrant_TenantId_Sid",
                schema: "base",
                table: "ImpersonationGrant",
                columns: new[] { "TenantId", "Sid" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImpersonationGrant",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "ImpersonatorUserName",
                schema: "base",
                table: "UserSession");
        }
    }
}
