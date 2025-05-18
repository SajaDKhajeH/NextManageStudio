using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class costCreateBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Cost_CreatedById",
                schema: "base",
                table: "Cost",
                column: "CreatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Person_CreatedById",
                schema: "base",
                table: "Cost",
                column: "CreatedById",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Person_CreatedById",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_CreatedById",
                schema: "base",
                table: "Cost");
        }
    }
}
