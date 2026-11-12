using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantDomainUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // APP-004 guard: two tenants with the same stored domain must be merged/renamed by hand first.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT DomainName FROM base.Tenant GROUP BY DomainName HAVING COUNT(*) > 1)
                    THROW 50006, 'APP-004: duplicate Tenant.DomainName values exist; resolve them before applying TenantDomainUnique.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "UX_Tenant_DomainName",
                schema: "base",
                table: "Tenant",
                column: "DomainName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Tenant_DomainName",
                schema: "base",
                table: "Tenant");
        }
    }
}
