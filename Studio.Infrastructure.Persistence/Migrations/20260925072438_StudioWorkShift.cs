using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StudioWorkShift : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "base",
                table: "Project",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateTable(
                name: "StudioWorkDay",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HallId = table.Column<long>(type: "bigint", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<byte>(type: "tinyint", nullable: false),
                    Day = table.Column<byte>(type: "tinyint", nullable: false),
                    MiladiDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsOff = table.Column<bool>(type: "bit", nullable: false),
                    ShiftCount = table.Column<byte>(type: "tinyint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioWorkDay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioWorkDay_Item_HallId",
                        column: x => x.HallId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudioWorkDay_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioWorkShift",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudioWorkDayId = table.Column<long>(type: "bigint", nullable: false),
                    ShiftNumber = table.Column<byte>(type: "tinyint", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    SlotDuration = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioWorkShift", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioWorkShift_StudioWorkDay_StudioWorkDayId",
                        column: x => x.StudioWorkDayId,
                        principalSchema: "base",
                        principalTable: "StudioWorkDay",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioWorkShiftStaff",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudioWorkShiftId = table.Column<long>(type: "bigint", nullable: false),
                    StaffUserRoleId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioWorkShiftStaff", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioWorkShiftStaff_StudioWorkShift_StudioWorkShiftId",
                        column: x => x.StudioWorkShiftId,
                        principalSchema: "base",
                        principalTable: "StudioWorkShift",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudioWorkShiftStaff_UserRole_StaffUserRoleId",
                        column: x => x.StaffUserRoleId,
                        principalSchema: "base",
                        principalTable: "UserRole",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Project_Code_TenantId1",
                schema: "base",
                table: "Project",
                columns: new[] { "Code", "TenantId" },
                unique: true,
                filter: "[Deleted] = 0 AND [Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudioWorkDay_CreatedById",
                schema: "base",
                table: "StudioWorkDay",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_StudioWorkDay_HallId_Year_Month_Day",
                schema: "base",
                table: "StudioWorkDay",
                columns: new[] { "HallId", "Year", "Month", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudioWorkShift_StudioWorkDayId",
                schema: "base",
                table: "StudioWorkShift",
                column: "StudioWorkDayId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioWorkShiftStaff_StaffUserRoleId",
                schema: "base",
                table: "StudioWorkShiftStaff",
                column: "StaffUserRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioWorkShiftStaff_StudioWorkShiftId",
                schema: "base",
                table: "StudioWorkShiftStaff",
                column: "StudioWorkShiftId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudioWorkShiftStaff",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StudioWorkShift",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StudioWorkDay",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Project_Code_TenantId1",
                schema: "base",
                table: "Project");

            migrationBuilder.AlterColumn<long>(
                name: "Code",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);
        }
    }
}
