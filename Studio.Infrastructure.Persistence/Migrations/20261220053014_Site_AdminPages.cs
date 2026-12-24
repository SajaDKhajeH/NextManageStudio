using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_AdminPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[,]
                {
                    { (short)47, "<span class='menu-icon'><i class='fas fa-globe'></i></span>", "SiteRequests.aspx", 7, true, "درخواست‌های وب‌سایت" },
                    { (short)48, "<span class='menu-icon'><i class='fas fa-sliders-h'></i></span>", "SiteSettings.aspx", 8, true, "تنظیمات وب‌سایت" }
                });

            // Secretaries get the requests inbox by default (it still only shows for studios with the website feature).
            migrationBuilder.Sql(@"
                INSERT INTO [base].[Permission] ([TenantId], [PageId], [UserRoleId], [CreatedById])
                SELECT ur.[TenantId], 47, ur.[Id], ur.[CreatedById]
                FROM [base].[UserRole] ur
                WHERE ur.[RoleId] = 5 AND ur.[Deleted] = 0
                  AND NOT EXISTS (SELECT 1 FROM [base].[Permission] p WHERE p.[UserRoleId] = ur.[Id] AND p.[PageId] = 47);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [base].[Permission] WHERE [PageId] IN (47, 48);");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)47);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)48);
        }
    }
}
