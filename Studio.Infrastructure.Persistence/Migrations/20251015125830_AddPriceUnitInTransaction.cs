using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceUnitInTransaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PriceUnit",
                schema: "base",
                table: "Transaction",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPrice",
                schema: "base",
                table: "Invoice",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql(@"UPDATE t
SET t.PriceUnit = CASE 
    WHEN EXISTS (
        SELECT 1 
        FROM [base].[Setting] s 
        WHERE s.TenantId = t.TenantId 
          AND s.[Key] = 'IsToman' 
          AND s.[Value] = '1'
    )
    THEN 'IRT'
    ELSE 'IRR'
END
FROM [base].[Transaction] t;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceUnit",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "DiscountPrice",
                schema: "base",
                table: "Invoice");
        }
    }
}
