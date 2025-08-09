using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class invoiceClean : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Item_TypePhotographyId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Person_DesignerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Person_PhotographerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_DesignerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_PhotographerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_TypePhotographyId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "IsGift",
                schema: "base",
                table: "InvoiceDetail");

            migrationBuilder.DropColumn(
                name: "ShotCount",
                schema: "base",
                table: "InvoiceDetail");

            migrationBuilder.DropColumn(
                name: "Delivered",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "DesignerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "IsForceDesign",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "IsGift",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "NeedEditedPictures",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "PhotographerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "TypePhotographyId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "base",
                table: "Invoice",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsGift",
                schema: "base",
                table: "InvoiceDetail",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<short>(
                name: "ShotCount",
                schema: "base",
                table: "InvoiceDetail",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "base",
                table: "Invoice",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Delivered",
                schema: "base",
                table: "Invoice",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsForceDesign",
                schema: "base",
                table: "Invoice",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsGift",
                schema: "base",
                table: "Invoice",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedEditedPictures",
                schema: "base",
                table: "Invoice",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TypePhotographyId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_DesignerId",
                schema: "base",
                table: "Invoice",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_PhotographerId",
                schema: "base",
                table: "Invoice",
                column: "PhotographerId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TypePhotographyId",
                schema: "base",
                table: "Invoice",
                column: "TypePhotographyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Item_TypePhotographyId",
                schema: "base",
                table: "Invoice",
                column: "TypePhotographyId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Person_DesignerId",
                schema: "base",
                table: "Invoice",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Person_PhotographerId",
                schema: "base",
                table: "Invoice",
                column: "PhotographerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
