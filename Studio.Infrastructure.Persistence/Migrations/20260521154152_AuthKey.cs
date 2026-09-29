using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuthKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuthKey_Person_CreatedById",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropForeignKey(
                name: "FK_OTPRateLimit_Person_CreatedById",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropIndex(
                name: "IX_OTPRateLimit_CreatedById",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropIndex(
                name: "IX_AuthKey_CreatedById",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropColumn(
                name: "Deleted",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropColumn(
                name: "DeletedById",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropColumn(
                name: "DeletedTime",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropColumn(
                name: "ModifiedById",
                schema: "base",
                table: "OTPRateLimit");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropColumn(
                name: "Deleted",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropColumn(
                name: "DeletedById",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropColumn(
                name: "DeletedTime",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.DropColumn(
                name: "ModifiedById",
                schema: "base",
                table: "AuthKey");

            migrationBuilder.RenameColumn(
                name: "ModifiedTime",
                schema: "base",
                table: "AuthKey",
                newName: "AuthenticatedTime");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreationTime",
                schema: "base",
                table: "OTPRateLimit",
                type: "datetime2(0)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)",
                oldDefaultValueSql: "GETDATE()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AuthenticatedTime",
                schema: "base",
                table: "AuthKey",
                newName: "ModifiedTime");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreationTime",
                schema: "base",
                table: "OTPRateLimit",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)");

            migrationBuilder.AddColumn<long>(
                name: "CreatedById",
                schema: "base",
                table: "OTPRateLimit",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "Deleted",
                schema: "base",
                table: "OTPRateLimit",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "DeletedById",
                schema: "base",
                table: "OTPRateLimit",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedTime",
                schema: "base",
                table: "OTPRateLimit",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ModifiedById",
                schema: "base",
                table: "OTPRateLimit",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CreatedById",
                schema: "base",
                table: "AuthKey",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "Deleted",
                schema: "base",
                table: "AuthKey",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "DeletedById",
                schema: "base",
                table: "AuthKey",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedTime",
                schema: "base",
                table: "AuthKey",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ModifiedById",
                schema: "base",
                table: "AuthKey",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OTPRateLimit_CreatedById",
                schema: "base",
                table: "OTPRateLimit",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_AuthKey_CreatedById",
                schema: "base",
                table: "AuthKey",
                column: "CreatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_AuthKey_Person_CreatedById",
                schema: "base",
                table: "AuthKey",
                column: "CreatedById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OTPRateLimit_Person_CreatedById",
                schema: "base",
                table: "OTPRateLimit",
                column: "CreatedById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }
    }
}
