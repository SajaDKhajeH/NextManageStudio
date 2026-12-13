using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerProfilePage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)40, "<span class='menu-icon'><i class='fas fa-id-card'></i></span>", "CustomerProfile.aspx", 22, false, "پرونده مشتری" });

            // Secretaries have the profile by default (product decision). Admins never need a row.
            migrationBuilder.Sql(@"
                INSERT INTO [base].[Permission] ([TenantId], [PageId], [UserRoleId], [CreatedById])
                SELECT ur.[TenantId], 40, ur.[Id], ur.[CreatedById]
                FROM [base].[UserRole] ur
                WHERE ur.[RoleId] = 5 AND ur.[Deleted] = 0
                  AND NOT EXISTS (SELECT 1 FROM [base].[Permission] p WHERE p.[UserRoleId] = ur.[Id] AND p.[PageId] = 40);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [base].[Permission] WHERE [PageId] = 40;");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)40);
        }
    }
}
