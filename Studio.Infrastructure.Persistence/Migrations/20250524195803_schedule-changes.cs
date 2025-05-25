using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class schedulechanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Invoice_InvoiceId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_LocationId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_PhotoTopicId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_DesignerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_PhotographerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_SchedulerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.AlterColumn<Guid>(
                name: "SchedulerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotoTopicId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Invoice_InvoiceId",
                schema: "base",
                table: "Schedule",
                column: "InvoiceId",
                principalSchema: "base",
                principalTable: "Invoice",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_LocationId",
                schema: "base",
                table: "Schedule",
                column: "LocationId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_PhotoTopicId",
                schema: "base",
                table: "Schedule",
                column: "PhotoTopicId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_DesignerId",
                schema: "base",
                table: "Schedule",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_PhotographerId",
                schema: "base",
                table: "Schedule",
                column: "PhotographerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_SchedulerId",
                schema: "base",
                table: "Schedule",
                column: "SchedulerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Invoice_InvoiceId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_LocationId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Item_PhotoTopicId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_DesignerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_PhotographerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_SchedulerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.AlterColumn<Guid>(
                name: "SchedulerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotoTopicId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Invoice_InvoiceId",
                schema: "base",
                table: "Schedule",
                column: "InvoiceId",
                principalSchema: "base",
                principalTable: "Invoice",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_LocationId",
                schema: "base",
                table: "Schedule",
                column: "LocationId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Item_PhotoTopicId",
                schema: "base",
                table: "Schedule",
                column: "PhotoTopicId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_DesignerId",
                schema: "base",
                table: "Schedule",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_PhotographerId",
                schema: "base",
                table: "Schedule",
                column: "PhotographerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Person_SchedulerId",
                schema: "base",
                table: "Schedule",
                column: "SchedulerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
