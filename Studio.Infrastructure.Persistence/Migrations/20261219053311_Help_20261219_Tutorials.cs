using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Help_20261219_Tutorials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HelpImage",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HelpImage", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HelpPage",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PageKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HelpPage", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HelpPageVersion",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HelpPageId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    RestoredFromVersionNo = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HelpPageVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HelpPageVersion_HelpPage_HelpPageId",
                        column: x => x.HelpPageId,
                        principalSchema: "base",
                        principalTable: "HelpPage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HelpImage_Key",
                schema: "base",
                table: "HelpImage",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HelpPage_PageKey",
                schema: "base",
                table: "HelpPage",
                column: "PageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HelpPageVersion_HelpPageId_VersionNo",
                schema: "base",
                table: "HelpPageVersion",
                columns: new[] { "HelpPageId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_HelpPageVersion_Published",
                schema: "base",
                table: "HelpPageVersion",
                column: "HelpPageId",
                unique: true,
                filter: "[Status] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HelpImage",
                schema: "base");

            migrationBuilder.DropTable(
                name: "HelpPageVersion",
                schema: "base");

            migrationBuilder.DropTable(
                name: "HelpPage",
                schema: "base");
        }
    }
}
