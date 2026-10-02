using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OTPRateLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuthKey",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Authenticated = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ExpirationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    IpAddress = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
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
                    table.PrimaryKey("PK_AuthKey", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthKey_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OTPRateLimit",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MobileNumber = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    NextAllowedRequestTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    BlockedUntil = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    IpAddress = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    LastRequestTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SessionStartTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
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
                    table.PrimaryKey("PK_OTPRateLimit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OTPRateLimit_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthKey_Authenticated",
                schema: "base",
                table: "AuthKey",
                column: "Authenticated");

            migrationBuilder.CreateIndex(
                name: "IX_AuthKey_CreatedById",
                schema: "base",
                table: "AuthKey",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_AuthKey_ExpirationTime",
                schema: "base",
                table: "AuthKey",
                column: "ExpirationTime");

            migrationBuilder.CreateIndex(
                name: "IX_OTPRateLimit_BlockedUntil",
                schema: "base",
                table: "OTPRateLimit",
                column: "BlockedUntil");

            migrationBuilder.CreateIndex(
                name: "IX_OTPRateLimit_CreatedById",
                schema: "base",
                table: "OTPRateLimit",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_OTPRateLimit_MobileNumber",
                schema: "base",
                table: "OTPRateLimit",
                column: "MobileNumber");

            migrationBuilder.CreateIndex(
                name: "IX_OTPRateLimit_NextAllowedRequestTime",
                schema: "base",
                table: "OTPRateLimit",
                column: "NextAllowedRequestTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthKey",
                schema: "base");

            migrationBuilder.DropTable(
                name: "OTPRateLimit",
                schema: "base");
        }
    }
}
