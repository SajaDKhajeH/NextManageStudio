using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillOnlinePaymentIsToman : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // APP-302: IsToman was never set by the OnlinePayment constructor; PriceUnit was. Data only, no schema change.
            migrationBuilder.Sql("UPDATE [base].[OnlinePayment] SET [IsToman] = 1 WHERE [PriceUnit] = N'IRT' AND [IsToman] = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not reversible in a meaningful way: the old value (always 0) was wrong.
        }
    }
}
