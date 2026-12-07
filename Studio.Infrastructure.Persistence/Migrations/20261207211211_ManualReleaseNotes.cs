using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ManualReleaseNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReleaseNoteBatch",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "SourceCommits",
                schema: "base",
                table: "ReleaseNoteItem");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SourceCommits",
                schema: "base",
                table: "ReleaseNoteItem",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReleaseNoteBatch",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommitsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    FromSha = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Generator = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Repo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ToSha = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReleaseNoteBatch", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNoteBatch_Repo_ToSha_FromSha",
                schema: "base",
                table: "ReleaseNoteBatch",
                columns: new[] { "Repo", "ToSha", "FromSha" },
                unique: true);
        }
    }
}
