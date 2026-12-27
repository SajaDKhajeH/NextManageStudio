using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantBookingUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BookingUrl",
                schema: "base",
                table: "Tenant",
                type: "nvarchar(59)",
                maxLength: 59,
                nullable: true);

            // Until now WebsiteUrl was the booking website. The studios that have the module, switched on or not, keep it going;
            // WebsiteUrl stays as it is, for the previous version and until somebody enters the studio's own website.
            // EXEC: the column does not exist yet when a script of all migrations is compiled.
            migrationBuilder.Sql(@"EXEC(N'UPDATE t SET [BookingUrl] = LTRIM(RTRIM(t.[WebsiteUrl]))
                FROM [base].[Tenant] t
                WHERE LTRIM(RTRIM(t.[WebsiteUrl])) NOT IN (N'''', N''-'')
                  AND EXISTS (SELECT 1 FROM [base].[TenantFeature] f WHERE f.[TenantId] = t.[Id] AND f.[Key] = N''booking-website'')')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BookingUrl",
                schema: "base",
                table: "Tenant");
        }
    }
}
