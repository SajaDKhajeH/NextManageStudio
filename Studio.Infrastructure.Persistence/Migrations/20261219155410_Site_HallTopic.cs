using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_HallTopic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HallTopic",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    HallId = table.Column<long>(type: "bigint", nullable: false),
                    SiteTopicId = table.Column<long>(type: "bigint", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    PatternOverrideId = table.Column<long>(type: "bigint", nullable: true),
                    SlotMinutes = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HallTopic", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HallTopic_BookingPattern_PatternOverrideId",
                        column: x => x.PatternOverrideId,
                        principalSchema: "base",
                        principalTable: "BookingPattern",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HallTopic_Item_HallId",
                        column: x => x.HallId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HallTopic_SiteTopic_SiteTopicId",
                        column: x => x.SiteTopicId,
                        principalSchema: "base",
                        principalTable: "SiteTopic",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HallTopic_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HallTopic_HallId",
                schema: "base",
                table: "HallTopic",
                column: "HallId");

            migrationBuilder.CreateIndex(
                name: "IX_HallTopic_PatternOverrideId",
                schema: "base",
                table: "HallTopic",
                column: "PatternOverrideId");

            migrationBuilder.CreateIndex(
                name: "IX_HallTopic_SiteTopicId",
                schema: "base",
                table: "HallTopic",
                column: "SiteTopicId");

            migrationBuilder.CreateIndex(
                name: "UX_HallTopic_Tenant_Hall_Topic",
                schema: "base",
                table: "HallTopic",
                columns: new[] { "TenantId", "HallId", "SiteTopicId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HallTopic",
                schema: "base");
        }
    }
}
