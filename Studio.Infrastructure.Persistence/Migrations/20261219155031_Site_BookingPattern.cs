using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_BookingPattern : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookingPattern",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingPattern", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingPattern_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_BookingPattern_Tenant_Kind",
                schema: "base",
                table: "BookingPattern",
                columns: new[] { "TenantId", "Kind" },
                unique: true);

            // The four fixed paths for every studio that already exists (new studios: TenantCreatedSeedData).
            migrationBuilder.Sql(@"
                INSERT INTO [base].[BookingPattern] ([TenantId], [Kind], [Title], [Active])
                SELECT t.[Id], v.[Kind], v.[Title], 1
                FROM [base].[Tenant] t
                CROSS JOIN (VALUES (1, N'کودک و نوزاد'), (2, N'خانوادگی'), (3, N'بارداری'), (4, N'فردی و پرتره')) v([Kind], [Title])
                WHERE NOT EXISTS (SELECT 1 FROM [base].[BookingPattern] p WHERE p.[TenantId] = t.[Id] AND p.[Kind] = v.[Kind]);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingPattern",
                schema: "base");
        }
    }
}
