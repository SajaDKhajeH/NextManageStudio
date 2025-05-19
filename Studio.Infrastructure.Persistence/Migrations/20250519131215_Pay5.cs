using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Pay5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pay_Person_FamilyId",
                schema: "base",
                table: "Pay");

            migrationBuilder.AddForeignKey(
                name: "FK_Pay_Family_FamilyId",
                schema: "base",
                table: "Pay",
                column: "FamilyId",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pay_Family_FamilyId",
                schema: "base",
                table: "Pay");

            migrationBuilder.AddForeignKey(
                name: "FK_Pay_Person_FamilyId",
                schema: "base",
                table: "Pay",
                column: "FamilyId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
