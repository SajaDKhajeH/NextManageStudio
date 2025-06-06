using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class project : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                schema: "base",
                table: "Schedule",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Priority",
                schema: "base",
                table: "Product",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Project",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StartDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    StartDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsForce = table.Column<bool>(type: "bit", nullable: false),
                    FilesDirectory = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Project", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Project_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Project_Item_StatusId",
                        column: x => x.StatusId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectExpense",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectExpenseType = table.Column<byte>(type: "tinyint", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectExpense", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_ProjectId",
                schema: "base",
                table: "Schedule",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_FamilyId",
                schema: "base",
                table: "Project",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_StatusId",
                schema: "base",
                table: "Project",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_Project_ProjectId",
                schema: "base",
                table: "Schedule",
                column: "ProjectId",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_Project_ProjectId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropTable(
                name: "ProjectExpense",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Project",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_ProjectId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.AlterColumn<int>(
                name: "Priority",
                schema: "base",
                table: "Product",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");
        }
    }
}
