using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class notificationProjectAndInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "InvoiceId",
                schema: "base",
                table: "Notification",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId",
                schema: "base",
                table: "Notification",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_InvoiceId",
                schema: "base",
                table: "Notification",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_ProjectId",
                schema: "base",
                table: "Notification",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notification_Invoice_InvoiceId",
                schema: "base",
                table: "Notification",
                column: "InvoiceId",
                principalSchema: "base",
                principalTable: "Invoice",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notification_Project_ProjectId",
                schema: "base",
                table: "Notification",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notification_Invoice_InvoiceId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropForeignKey(
                name: "FK_Notification_Project_ProjectId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropIndex(
                name: "IX_Notification_InvoiceId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropIndex(
                name: "IX_Notification_ProjectId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "InvoiceId",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "base",
                table: "Notification");
        }
    }
}
