using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_WebsiteBookingMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SiteProfile_WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile",
                column: "WebsiteBookingMethodId");

            migrationBuilder.AddForeignKey(
                name: "FK_SiteProfile_Item_WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile",
                column: "WebsiteBookingMethodId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            // The «وب‌سایت» booking method for every studio that already exists (new studios: TenantCreatedSeedData).
            // Linked by the id the insert returns, never by title: a studio may already have an item with that name.
            migrationBuilder.Sql(@"
                DECLARE @created TABLE ([TenantId] int NOT NULL, [ItemId] bigint NOT NULL);

                INSERT INTO [base].[Item] ([TenantId], [CategoryId], [Title], [Active], [Priority], [CreatedById], [CustomerAgreement])
                OUTPUT inserted.[TenantId], inserted.[Id] INTO @created
                SELECT p.[TenantId], 190, N'وب‌سایت', 1,
                       CAST((SELECT ISNULL(MAX(i.[Priority]), 0) + 1 FROM [base].[Item] i WHERE i.[TenantId] = p.[TenantId] AND i.[CategoryId] = 190) AS smallint),
                       1, 0
                FROM [base].[SiteProfile] p
                WHERE p.[WebsiteBookingMethodId] IS NULL;

                UPDATE p SET p.[WebsiteBookingMethodId] = c.[ItemId]
                FROM [base].[SiteProfile] p
                JOIN @created c ON c.[TenantId] = p.[TenantId];
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SiteProfile_Item_WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropIndex(
                name: "IX_SiteProfile_WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "WebsiteBookingMethodId",
                schema: "base",
                table: "SiteProfile");
        }
    }
}
