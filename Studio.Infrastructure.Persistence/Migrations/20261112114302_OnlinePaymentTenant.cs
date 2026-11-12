using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OnlinePaymentTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                schema: "base",
                table: "OnlinePayment",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // SEC-D03 backfill: a payment belongs to its family's tenant. Abort if any row cannot be placed.
            migrationBuilder.Sql("""
                UPDATE op SET op.TenantId = f.TenantId
                FROM base.OnlinePayment AS op
                INNER JOIN base.Family AS f ON f.Id = op.FamilyId;

                IF EXISTS (SELECT 1 FROM base.OnlinePayment WHERE TenantId = 0)
                    THROW 50004, 'SEC-D03: OnlinePayment rows without a family tenant; fix them before applying OnlinePaymentTenant.', 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "OnlinePayment");
        }
    }
}
