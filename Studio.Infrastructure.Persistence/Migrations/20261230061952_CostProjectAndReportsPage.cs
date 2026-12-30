using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CostProjectAndReportsPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ProjectId",
                schema: "base",
                table: "Cost",
                type: "bigint",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)49, "<span class='menu-icon'><i class='fas fa-chart-bar'></i></span>", "ManagementReports.aspx", 56, true, "گزارش‌های مدیریتی" });

            migrationBuilder.CreateIndex(
                name: "IX_Cost_ProjectId",
                schema: "base",
                table: "Cost",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cost_Project_ProjectId",
                schema: "base",
                table: "Cost",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cost_Project_ProjectId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DropIndex(
                name: "IX_Cost_ProjectId",
                schema: "base",
                table: "Cost");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)49);

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "base",
                table: "Cost");

        }
    }
}
