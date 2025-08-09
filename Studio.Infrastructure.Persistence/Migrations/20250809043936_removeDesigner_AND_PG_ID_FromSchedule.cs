using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class removeDesigner_AND_PG_ID_FromSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_DesignerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Person_PhotographerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_DesignerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_PhotographerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)5);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)13);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)15);

            migrationBuilder.DropColumn(
                name: "DesignerId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "PhotographerId",
                schema: "base",
                table: "Schedule");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)5, "RequestStatus.aspx", 40, true, "وضعیت فاکتورها" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "Title" },
                values: new object[] { (short)13, "AddEditFactor.aspx", 120, "ثبت فاکتور" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)15, "Permission.aspx", 140, true, "دسترسی ها" });

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_DesignerId",
                schema: "base",
                table: "Schedule",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_PhotographerId",
                schema: "base",
                table: "Schedule",
                column: "PhotographerId");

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
        }
    }
}
