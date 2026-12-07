using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReleaseNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReleaseNote",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReleaseDate = table.Column<DateTime>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReleaseNote", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReleaseNoteBatch",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Repo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    FromSha = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    ToSha = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Generator = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    CommitsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReleaseNoteBatch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReleaseNoteItem",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReleaseNoteId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Area = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    SourceCommits = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedByTenantId = table.Column<int>(type: "int", nullable: true),
                    ModifiedByUserId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReleaseNoteItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReleaseNoteItem_ReleaseNote_ReleaseNoteId",
                        column: x => x.ReleaseNoteId,
                        principalSchema: "base",
                        principalTable: "ReleaseNote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNote_ReleaseDate",
                schema: "base",
                table: "ReleaseNote",
                column: "ReleaseDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNoteBatch_Repo_ToSha_FromSha",
                schema: "base",
                table: "ReleaseNoteBatch",
                columns: new[] { "Repo", "ToSha", "FromSha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNoteItem_ReleaseNoteId",
                schema: "base",
                table: "ReleaseNoteItem",
                column: "ReleaseNoteId");

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNoteItem_Status_ReleaseNoteId",
                schema: "base",
                table: "ReleaseNoteItem",
                columns: new[] { "Status", "ReleaseNoteId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReleaseNoteBatch",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ReleaseNoteItem",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ReleaseNote",
                schema: "base");
        }
    }
}
