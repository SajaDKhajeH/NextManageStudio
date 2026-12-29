using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectWorkDone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectVideo",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DoneById",
                schema: "base",
                table: "ProjectVideo",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectPhoto",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DoneById",
                schema: "base",
                table: "ProjectPhoto",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectAlbum",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DoneById",
                schema: "base",
                table: "ProjectAlbum",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectVideo");

            migrationBuilder.DropColumn(
                name: "DoneById",
                schema: "base",
                table: "ProjectVideo");

            migrationBuilder.DropColumn(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectPhoto");

            migrationBuilder.DropColumn(
                name: "DoneById",
                schema: "base",
                table: "ProjectPhoto");

            migrationBuilder.DropColumn(
                name: "DoneAtUtc",
                schema: "base",
                table: "ProjectAlbum");

            migrationBuilder.DropColumn(
                name: "DoneById",
                schema: "base",
                table: "ProjectAlbum");
        }
    }
}
