using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectToInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_ProjectId",
                schema: "base",
                table: "Invoice",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Project_ProjectId",
                schema: "base",
                table: "Invoice",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Project_ProjectId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_ProjectId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "base",
                table: "Invoice");
        }
    }
}
