using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BookingMethodAndMinimumPhotoCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BookingMethodId",
                schema: "base",
                table: "Schedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumPhotoCount",
                schema: "base",
                table: "Schedule",
                type: "int",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[] { (short)190, false, "طریقه نوبت‌گیری" });

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_BookingMethodId",
                schema: "base",
                table: "Schedule",
                column: "BookingMethodId");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_BookingMethodId",
                schema: "base",
                table: "Schedule",
                column: "BookingMethodId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            // Starting choices for the tenants that already exist (new ones get them from TenantCreatedSeedData).
            // The category is new, so no tenant can have items in it yet. 1 = SeedConstants.AdminId.
            migrationBuilder.Sql(@"
                INSERT INTO [base].[Item] ([TenantId], [CategoryId], [Title], [Priority], [CreatedById], [CustomerAgreement])
                SELECT t.[Id], 190, v.[Title], v.[Priority], 1, 0
                FROM [base].[Tenant] t
                CROSS JOIN (VALUES (N'تلفنی', 1), (N'حضوری', 2), (N'فضای مجازی', 3)) v([Title], [Priority]);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_BookingMethodId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_BookingMethodId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.Sql("DELETE FROM [base].[Item] WHERE [CategoryId] = 190;");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Category",
                keyColumn: "Id",
                keyValue: (short)190);

            migrationBuilder.DropColumn(
                name: "BookingMethodId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "MinimumPhotoCount",
                schema: "base",
                table: "Schedule");
        }
    }
}
