using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueBusinessKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PERSIST-05: refuse (with a clear message) instead of guessing which duplicate is right. List them with
            // Scripts/PERSIST-05_find_duplicate_business_keys.sql, resolve, then re-run the migration.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [base].[Tenant] GROUP BY [ApiKey] HAVING COUNT(*) > 1)
    THROW 50051, N'PERSIST-05: duplicate Tenant.ApiKey values. See Scripts/PERSIST-05_find_duplicate_business_keys.sql', 1;
IF EXISTS (SELECT 1 FROM [base].[ShortUrl] GROUP BY [Token] HAVING COUNT(*) > 1)
    THROW 50052, N'PERSIST-05: duplicate ShortUrl.Token values. See Scripts/PERSIST-05_find_duplicate_business_keys.sql', 1;
IF EXISTS (SELECT 1 FROM [base].[Setting] GROUP BY [TenantId], [Key] HAVING COUNT(*) > 1)
    THROW 50053, N'PERSIST-05: duplicate Setting (TenantId, Key) rows. See Scripts/PERSIST-05_find_duplicate_business_keys.sql', 1;
IF EXISTS (SELECT 1 FROM [base].[Person] WHERE [Discriminator] = N'User' AND [Deleted] = 0 AND [UserName] IS NOT NULL AND [UserName] <> N''
           GROUP BY [TenantId], [UserName] HAVING COUNT(*) > 1)
    THROW 50054, N'PERSIST-05: duplicate live user names in a tenant. See Scripts/PERSIST-05_find_duplicate_business_keys.sql', 1;");

            migrationBuilder.CreateIndex(
                name: "UX_Tenant_ApiKey",
                schema: "base",
                table: "Tenant",
                column: "ApiKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ShortUrl_Token",
                schema: "base",
                table: "ShortUrl",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Setting_TenantId_Key",
                schema: "base",
                table: "Setting",
                columns: new[] { "TenantId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_User_TenantId_UserName",
                schema: "base",
                table: "Person",
                columns: new[] { "TenantId", "UserName" },
                unique: true,
                filter: "[Discriminator] = N'User' AND [Deleted] = 0 AND [UserName] IS NOT NULL AND [UserName] <> N''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Tenant_ApiKey",
                schema: "base",
                table: "Tenant");

            migrationBuilder.DropIndex(
                name: "UX_ShortUrl_Token",
                schema: "base",
                table: "ShortUrl");

            migrationBuilder.DropIndex(
                name: "UX_Setting_TenantId_Key",
                schema: "base",
                table: "Setting");

            migrationBuilder.DropIndex(
                name: "UX_User_TenantId_UserName",
                schema: "base",
                table: "Person");
        }
    }
}
