using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_SiteProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteProfile",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteProfile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiteProfile_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_SiteProfile_TenantId",
                schema: "base",
                table: "SiteProfile",
                column: "TenantId",
                unique: true);

            // Every existing studio gets its (switched-off) website profile; new ones get it from TenantCreatedSeedData.
            migrationBuilder.Sql(@"
                INSERT INTO [base].[SiteProfile] ([TenantId], [Enabled], [CreatedAtUtc], [UpdatedAtUtc])
                SELECT t.[Id], 0, SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM [base].[Tenant] t
                WHERE NOT EXISTS (SELECT 1 FROM [base].[SiteProfile] p WHERE p.[TenantId] = t.[Id]);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteProfile",
                schema: "base");
        }
    }
}
