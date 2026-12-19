using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_TopicAndMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteTopic",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Shown = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PatternId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteTopic", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiteTopic_BookingPattern_PatternId",
                        column: x => x.PatternId,
                        principalSchema: "base",
                        principalTable: "BookingPattern",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SiteTopic_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SiteTopic_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SiteMedia",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<byte>(type: "tinyint", nullable: false),
                    SiteTopicId = table.Column<long>(type: "bigint", nullable: true),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false),
                    ContentType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Size = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteMedia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiteMedia_SiteTopic_SiteTopicId",
                        column: x => x.SiteTopicId,
                        principalSchema: "base",
                        principalTable: "SiteTopic",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SiteMedia_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteMedia_SiteTopicId",
                schema: "base",
                table: "SiteMedia",
                column: "SiteTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_SiteMedia_TenantId_SiteTopicId",
                schema: "base",
                table: "SiteMedia",
                columns: new[] { "TenantId", "SiteTopicId" });

            migrationBuilder.CreateIndex(
                name: "UX_SiteMedia_Logo",
                schema: "base",
                table: "SiteMedia",
                column: "TenantId",
                unique: true,
                filter: "[Purpose] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_SiteMedia_PublicId",
                schema: "base",
                table: "SiteMedia",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SiteTopic_ItemId",
                schema: "base",
                table: "SiteTopic",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SiteTopic_PatternId",
                schema: "base",
                table: "SiteTopic",
                column: "PatternId");

            migrationBuilder.CreateIndex(
                name: "UX_SiteTopic_Tenant_Item",
                schema: "base",
                table: "SiteTopic",
                columns: new[] { "TenantId", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteMedia",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SiteTopic",
                schema: "base");
        }
    }
}
