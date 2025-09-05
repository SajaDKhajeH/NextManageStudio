using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NullableEndDateForProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "FamilyId1",
                schema: "base",
                table: "Invoice",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_FamilyId1",
                schema: "base",
                table: "Invoice",
                column: "FamilyId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Family_FamilyId1",
                schema: "base",
                table: "Invoice",
                column: "FamilyId1",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Family_FamilyId1",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_FamilyId1",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "FamilyId1",
                schema: "base",
                table: "Invoice");
        }
    }
}
