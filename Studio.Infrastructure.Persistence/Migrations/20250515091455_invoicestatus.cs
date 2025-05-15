using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class invoicestatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MaxPercentForSetDiscount",
                schema: "base",
                table: "Person",
                newName: "MaxDiscountPriceAllow");

            migrationBuilder.AddColumn<int>(
                name: "InvoiceStatusId",
                schema: "base",
                table: "Invoice",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "InvoiceStatus",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    NotificationTemplate = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsRemovable = table.Column<bool>(type: "bit", nullable: false),
                    IsEditable = table.Column<bool>(type: "bit", nullable: false),
                    SendToFather = table.Column<bool>(type: "bit", nullable: false),
                    SendToMother = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifieddBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceStatus", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_InvoiceStatusId",
                schema: "base",
                table: "Invoice",
                column: "InvoiceStatusId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_InvoiceStatus_InvoiceStatusId",
                schema: "base",
                table: "Invoice",
                column: "InvoiceStatusId",
                principalSchema: "base",
                principalTable: "InvoiceStatus",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_InvoiceStatus_InvoiceStatusId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropTable(
                name: "InvoiceStatus",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_InvoiceStatusId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "InvoiceStatusId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.RenameColumn(
                name: "MaxDiscountPriceAllow",
                schema: "base",
                table: "Person",
                newName: "MaxPercentForSetDiscount");
        }
    }
}
